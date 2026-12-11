internal sealed class FileSpec
{
    internal readonly string Path, Patch, Original, Russian;
    internal FileSpec(string path, string patch, string original, string russian)
    {
        Path = path;
        Patch = patch;
        Original = original;
        Russian = russian;
    }
}

internal static class ReleaseFiles
{
    internal static readonly FileSpec[] All = {
        new FileSpec(@"CONFIG\DATA\MFONT-0.DAT", "CONFIG-DATA-MFONT-0.DAT.ips", "c4369ed33f692fceac5c13d1d18a16d03907842ea800bb46be38cb9452fe9ac0", "09184864f81fe7d863d9a917858a65e35b5f6ba21349dd9cad8bafda059b107f"),
        new FileSpec(@"CONFIG\DATA\MFONT-0.TAB", "CONFIG-DATA-MFONT-0.TAB.ips", "5634d5f33d571459f9116208e90d57055ee719620ab3503aea1b4a4b3fea27bb", "418cb2d19001d97dbbd6b1b01a83d15819db7e00cc1d5cf87071ec6b1e28e275"),
        new FileSpec(@"CONFIG\MAIN.EXE", "CONFIG-MAIN.EXE.ips", "f3600c6a5830002e11fcb5688b7995a9ad0382c13a420774152f882ad5ab6b13", "3ad403a79b64771c16e675f80da1af125d0f5a5af37746c463ccb083291839dc"),
        new FileSpec(@"GAME\DATA\LANG0-0.DAT", "GAME-DATA-LANG0-0.DAT.ips", "14ab86a5b27f99706d25fac7894e108ebb20e61df9c1c3e685e12e38fc88def4", "eeb110338b8503408ae885c4366b4a0b130401faa8d015e6eacc308a0fe6e26c"),
        new FileSpec(@"GAME\DATA\MFONT-0.DAT", "GAME-DATA-MFONT-0.DAT.ips", "6c13e9674baa2b67ef2ef716a0d7047a28e8154f45d2abcb0e5bea82420d4829", "fd227f39ac768696eb9a286d730ebdffef52d6fda8631eb9d7c8500682782bf6"),
        new FileSpec(@"GAME\DATA\MFONT-0.TAB", "GAME-DATA-MFONT-0.TAB.ips", "15358644b5004e9ada5f1cd170e8936acac1aa89aef09897b51bc52219990a87", "c49d29becef0bda7b0225a0ae619a94f30c83df048a46e65219cfd58f855c968"),
        new FileSpec(@"GAME\MAIN.EXE", "GAME-MAIN.EXE.ips", "fba72de2cee7f92dc26801ab2ee6a7c6f8c84aefb8cdab0da1fbcee532b5dc79", "d2b49ef958f770a92500ea4a619b1dafc36f1417c2e19865233b219b73904612")
    };
}
