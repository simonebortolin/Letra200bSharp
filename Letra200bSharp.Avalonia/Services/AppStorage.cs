namespace Letra200bSharp.Avalonia.Services;

/// <summary>Where the app keeps its small JSON documents between runs.</summary>
public interface IAppStorage
{
    /// <returns>The saved content, or <c>null</c> if nothing was ever saved under that name.</returns>
    string? Read(string name);

    void Write(string name, string content);
}

/// <summary>Files in the user's local application data folder.</summary>
public sealed class FileAppStorage : IAppStorage
{
    private static string PathOf(string name) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Letra200bSharp", name);

    public string? Read(string name) => File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;

    public void Write(string name, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name))!);
        File.WriteAllText(PathOf(name), content);
    }
}

/// <summary>The storage in use - a platform without a persistent file system replaces it at startup.</summary>
public static class AppStorage
{
    public static IAppStorage Current { get; set; } = new FileAppStorage();
}
