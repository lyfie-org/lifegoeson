namespace Iamalive.Tests.Support;

public static class ScratchFolder
{
    public static string Create()
    {
        var path = Path.Combine(Path.GetTempPath(), "iamalive-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
