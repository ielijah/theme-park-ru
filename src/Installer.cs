using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

internal static class Installer
{
    private static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    private const string BackupFolder = "ThemePark-RU-backup";

    private static string FindGame()
    {
        foreach (RegistryView view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
        {
            using (var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var game = hive.OpenSubKey(@"SOFTWARE\GOG.com\Games\1207660423"))
            {
                if (game != null && Directory.Exists(game.GetValue("path") as string))
                    return game.GetValue("path") as string;
            }
        }
        return @"C:\GOG Games\Theme Park";
    }

    private static int Main(string[] args)
    {
        bool interactive = args.Length == 0;
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            string root;
            bool restore;
            if (interactive)
            {
                Console.WriteLine("Theme Park (1994, GOG) — русификатор 1.0.0");
                Console.WriteLine("Закройте игру и окно настройки звука.");
                string found = FindGame();
                Console.WriteLine("Папка игры: " + found);
                Console.WriteLine("Нажмите Enter или введите другой путь.");
                string entered = Console.ReadLine();
                if (entered == null) return 1;
                root = entered.Trim().Trim('"');
                if (root.Length == 0) root = found;
                Console.WriteLine("1 — установить перевод, 2 — вернуть оригинал, 0 — выход");
                string choice = Console.ReadLine();
                if (choice != "1" && choice != "2") return 0;
                restore = choice == "2";
            }
            else
            {
                if (args.Length != 2 || (args[0] != "install" && args[0] != "restore"))
                    throw new ArgumentException("ThemeParkRU.exe install|restore \"папка игры\"");
                root = args[1];
                restore = args[0] == "restore";
            }
            Apply(Path.GetFullPath(root), restore);
            Console.WriteLine(restore ? "Оригинальные файлы проверены и восстановлены." :
                "Русский перевод установлен. Запускайте игру обычным ярлыком GOG.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Операция не завершена. " + ex.Message);
            return 1;
        }
        finally
        {
            if (interactive) { Console.WriteLine("Нажмите Enter для выхода."); Console.ReadLine(); }
        }
    }

    private sealed class Change
    {
        internal string Path, Backup, Stage;
        internal byte[] Before, After;
    }

    private static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }

    private static void Apply(string root, bool restore)
    {
        if (!File.Exists(Path.Combine(root, @"GAME\MAIN.EXE")))
            throw new InvalidDataException("Выберите корневую папку GOG-версии с подпапками GAME и CONFIG.");
        using (var gate = new FileStream(Path.Combine(root, ".theme-park-ru.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose))
        {
            var changes = new List<Change>();
            foreach (var spec in ReleaseFiles.All)
            {
                string path = Path.Combine(root, spec.Path);
                byte[] current = File.ReadAllBytes(path);
                string actual = Hash(current);
                if (actual == (restore ? spec.Original : spec.Russian)) continue;
                if (actual != (restore ? spec.Russian : spec.Original))
                    throw new InvalidDataException("Неизвестная версия или изменённый файл: " + spec.Path);

                string backup = Path.Combine(root, BackupFolder, spec.Path);
                if (restore && !File.Exists(backup))
                    throw new FileNotFoundException("Не найдена резервная копия: " + backup);
                byte[] saved = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
                if (saved != null && Hash(saved) != spec.Original)
                    throw new InvalidDataException("Резервная копия отличается от оригинала: " + backup);
                byte[] next = restore ? saved : ReadPatch(current, Path.Combine(Home, "patches", spec.Patch));
                if (Hash(next) != (restore ? spec.Original : spec.Russian))
                    throw new InvalidDataException("Не совпала контрольная сумма: " + spec.Path);
                changes.Add(new Change { Path = path, Backup = backup, Before = current, After = next });
            }
            Commit(changes, restore);
        }
    }

    private static string WriteNextTo(string path, byte[] contents)
    {
        string tmp = Path.Combine(Path.GetDirectoryName(path), ".theme-park-ru-" + Guid.NewGuid().ToString("N") + ".tmp");
        try { File.WriteAllBytes(tmp, contents); return tmp; }
        catch { if (File.Exists(tmp)) File.Delete(tmp); throw; }
    }

    private static void Commit(List<Change> changes, bool restore)
    {
        var done = new Stack<Change>();
        try
        {
            foreach (Change item in changes)
            {
                if (!restore && !File.Exists(item.Backup))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(item.Backup));
                    string tmp = WriteNextTo(item.Backup, item.Before);
                    try { File.Move(tmp, item.Backup); } finally { File.Delete(tmp); }
                }
                item.Stage = WriteNextTo(item.Path, item.After);
            }
            foreach (Change item in changes)
            {
                if (Hash(File.ReadAllBytes(item.Path)) != Hash(item.Before))
                    throw new IOException("Файл изменился во время установки: " + item.Path);
                File.Replace(item.Stage, item.Path, null);
                done.Push(item);
                if (Hash(File.ReadAllBytes(item.Path)) != Hash(item.After))
                    throw new IOException("Записанный файл не прошёл проверку: " + item.Path);
            }
        }
        catch
        {
            while (done.Count != 0)
            {
                Change item = done.Pop();
                string tmp = WriteNextTo(item.Path, item.Before);
                try { File.Replace(tmp, item.Path, null); } finally { File.Delete(tmp); }
            }
            throw;
        }
        finally
        {
            foreach (Change item in changes)
                if (item.Stage != null) File.Delete(item.Stage);
        }
    }

    // IPS stores offsets and lengths in big-endian order. These patches use literal records.
    private static int ReadNumber(BinaryReader input, int count)
    {
        int value = 0;
        for (int i = 0; i < count; i++) value = (value << 8) | input.ReadByte();
        return value;
    }

    private static byte[] ReadPatch(byte[] original, string file)
    {
        using (var input = new BinaryReader(File.OpenRead(file)))
        using (var output = new MemoryStream())
        {
            if (Encoding.ASCII.GetString(input.ReadBytes(5)) != "PATCH")
                throw new InvalidDataException("Неверный формат патча: " + file);
            output.Write(original, 0, original.Length);
            int offset;
            while ((offset = ReadNumber(input, 3)) != 0x454F46)
            {
                int count = ReadNumber(input, 2);
                if (count == 0) throw new InvalidDataException("Неожиданная запись в патче.");
                byte[] data = input.ReadBytes(count);
                if (data.Length != count) throw new EndOfStreamException();
                output.Position = offset;
                output.Write(data, 0, count);
            }
            output.SetLength(ReadNumber(input, 3));
            if (input.BaseStream.Position != input.BaseStream.Length)
                throw new InvalidDataException("Лишние данные в патче.");
            return output.ToArray();
        }
    }
}
