using System.Runtime.InteropServices.JavaScript;
using Letra200bSharp.Avalonia.Services;

namespace Letra200bSharp.Avalonia.Browser;

/// <summary>The browser's localStorage: .NET's file system there is in memory, and gone on reload.</summary>
internal sealed partial class LocalStorageAppStorage : IAppStorage
{
    private const string Prefix = "Letra200bSharp/";

    public string? Read(string name) => GetItem(Prefix + name);

    public void Write(string name, string content) => SetItem(Prefix + name, content);

    [JSImport("globalThis.localStorage.getItem")]
    private static partial string? GetItem(string key);

    [JSImport("globalThis.localStorage.setItem")]
    private static partial void SetItem(string key, string value);
}
