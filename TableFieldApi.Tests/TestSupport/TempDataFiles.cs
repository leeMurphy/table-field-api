namespace TableFieldApi.Tests.TestSupport;

/// <summary>Creates an isolated temp directory for a single test's data files, deleted on dispose.</summary>
public sealed class TempDataFiles : IDisposable
{
    public string Directory { get; }

    public TempDataFiles()
    {
        Directory = Path.Combine(Path.GetTempPath(), $"TableFieldApiTests_{Guid.NewGuid()}");
        System.IO.Directory.CreateDirectory(Directory);
    }

    public string WriteFile(string fileName, string content)
    {
        var path = Path.Combine(Directory, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    public string PathFor(string fileName) => Path.Combine(Directory, fileName);

    public void Dispose()
    {
        if (System.IO.Directory.Exists(Directory))
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
    }
}
