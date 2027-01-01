namespace Iamalive.Data;

public sealed record DataDirectory(string Root)
{
    public string DatabaseFile => Path.Combine(Root, "iamalive.db");

    public string SnapshotFolder => Path.Combine(Root, "snapshots");

    public bool IsWritable()
    {
        var probe = Path.Combine(Root, ".write-check");
        try
        {
            File.WriteAllBytes(probe, [1]);
            File.Delete(probe);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
