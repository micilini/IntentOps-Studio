namespace IntentOps.Core.Persistence;

internal static class SqliteEncryptionBootstrapper
{
    private static int initialized;

    public static void EnsureInitialized()
    {
        if (Interlocked.Exchange(ref initialized, 1) == 1)
        {
            return;
        }

        SQLitePCL.Batteries_V2.Init();
    }
}
