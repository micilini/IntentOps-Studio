namespace IntentOps.Core.Tests.TestInfrastructure;

public sealed class TempDirectoryFixture : IDisposable
{
    public TempDirectoryFixture()
    {
        RootPath = Path.Combine(Path.GetTempPath(), "IntentOpsTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(RootPath))
            {
                Directory.Delete(RootPath, true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
