using Avalonia;
using Avalonia.Browser;
using Avalonia.Platform;
using Letra200bSharp;
using Letra200bSharp.Avalonia;
using Letra200bSharp.Avalonia.Browser;
using Letra200bSharp.Avalonia.Services;

internal static class Program
{
    private static Task Main()
    {
        App.DeviceProvider = new WebBluetoothDeviceProvider();
        AppStorage.Current = new LocalStorageAppStorage();
        return BuildAvaloniaApp().StartBrowserAppAsync("out");
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .AfterPlatformServicesSetup(_ => FontCatalog.Register("Inter", ReadInter("Regular"), ReadInter("Bold")));

    private static byte[] ReadInter(string weight)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/Inter-{weight}.ttf"));
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
