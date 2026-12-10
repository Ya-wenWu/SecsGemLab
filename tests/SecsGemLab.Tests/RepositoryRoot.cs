namespace SecsGemLab.Tests;

/// <summary>Locates files that live in the repository (samples, project files) from the test output folder.</summary>
internal static class RepositoryRoot
{
    private static readonly Lazy<string> Root = new(Find);

    public static string Path => Root.Value;

    public static string Combine(string relativePath) => System.IO.Path.Combine(Path, relativePath);

    private static string Find()
    {
        var overridePath = Environment.GetEnvironmentVariable("SECSGEMLAB_ROOT");
        if (!string.IsNullOrEmpty(overridePath))
        {
            return overridePath;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "SecsGemLab.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("SecsGemLab.sln not found above the test output directory.");
    }
}
