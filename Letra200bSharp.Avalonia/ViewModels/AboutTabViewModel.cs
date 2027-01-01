using System.Reflection;
using CommunityToolkit.Mvvm.Input;
using Letra200bSharp.Avalonia.Resources;

namespace Letra200bSharp.Avalonia.ViewModels;

/// <summary>One clickable row in the "Used libraries" or "Acknowledgements" list.</summary>
/// <param name="Name">The library/project's display name.</param>
/// <param name="Url">Where <see cref="AboutTabViewModel.OpenLinkCommand"/> sends the user.</param>
/// <param name="Description">One-line blurb of what it's used for / credited for.</param>
public record AboutLinkItem(string Name, string Url, string Description);

public partial class AboutTabViewModel : ViewModelBase
{
    /// <summary>
    /// Wired up by the view (needs a TopLevel to launch the system browser), since the
    /// ViewModel itself has no platform/visual-tree access - same reasoning as
    /// <see cref="ImageTabViewModel.PickFileAsync"/>.
    /// </summary>
    public Func<string, Task>? OpenLinkAsync { get; set; }

    public string AppName => "Letra200bSharp";

    public string AppTagline => Strings.AboutTab_Tagline;

    /// <summary>
    /// The build's full version including any pre-release suffix (e.g. "1.5.0-pr.12.34" for a
    /// pull request pre-release), or "dev" if it was built without one.
    /// </summary>
    public string AppVersion { get; } = FormatVersion();

    public string RepositoryUrl => "https://github.com/simonebortolin/Letra200bSharp";

    public string LicenseUrl => "https://github.com/simonebortolin/Letra200bSharp/blob/main/LICENSE";

    public IReadOnlyList<AboutLinkItem> Libraries { get; } = BuildLibraries();

    /// <summary>
    /// Builds the credited library list, leaving out two entries the running build/platform
    /// doesn't actually use: <c>CommandLineParser</c> only backs the desktop head's CLI mode (the
    /// Android head never builds it in), and <c>CsWin32</c> is Windows-only P/Invoke (reattaching
    /// the CLI's output to the parent console), so it's skipped even on a desktop Linux run.
    /// </summary>
    private static IReadOnlyList<AboutLinkItem> BuildLibraries()
    {
        var libraries = new List<AboutLinkItem>
        {
            new("SkiaSharp", "https://github.com/mono/SkiaSharp", "Image processing - resizing/thresholding source images, rendering text and barcodes, generating label previews"),
            OperatingSystem.IsBrowser()
                ? new("Inter", "https://rsms.me/inter/", "The font used for labels in the browser, which can't read the system's fonts")
                : new("InTheHand.BluetoothLE", "https://github.com/inthehand/32feet", "Cross-platform Bluetooth LE scanning and GATT communication with the printer"),
            new("CodeGlyphX", "https://github.com/EvotecIT/CodeGlyphX", "Encoding 1D (Code128, Code39, EAN/UPC, ...) and 2D (QR, Micro QR, rMQR, Data Matrix) barcode data into the module pattern printed on the label"),
            new("Avalonia", "https://avaloniaui.net/", "Cross-platform UI framework behind the desktop, Android and web apps"),
            new("Avalonia Cascadia Theme", "https://github.com/simonebortolin/CascadiaUI", "The app's visual theme - light/dark styling, toast notifications, busy overlays"),
            new("CommunityToolkit.Mvvm", "https://learn.microsoft.com/en-gb/dotnet/communitytoolkit/", "MVVM boilerplate - source-generated observable properties and relay commands"),
        };

        // Only the Android and browser heads lack a CLI entirely - both desktop TFMs (Windows and Linux) build it in.
        if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsBrowser())
        {
            libraries.Add(new("CommandLineParser", "https://github.com/commandlineparser/commandline", "Parsing arguments in the desktop app's headless CLI mode"));
        }

        if (OperatingSystem.IsWindows())
        {
            libraries.Add(new("CsWin32", "https://github.com/microsoft/cswin32", "Source-generated, type-safe P/Invoke on Windows"));
        }

        return libraries;
    }

    public IReadOnlyList<AboutLinkItem> Acknowledgements { get; } =
    [
        new("letra200bsharp", "https://github.com/brz/letra200bsharp", "The original C# project this repository is forked from"),
        new("lt200b", "https://github.com/alexhorn/lt200b", "Python reference implementation the printing protocol is based on"),
        new("dymo-bluetooth", "https://github.com/ysfchn/dymo-bluetooth", "Reverse-engineered documentation of the LetraTag 200B's BLE service/characteristic UUIDs and status codes"),
        new("homeassistant_letratag", "https://github.com/renaudallard/homeassistant_letratag", "Home Assistant integration with its own BLE protocol reference (chunk framing, sequence numbering, manufacturer advertisement data)"),
        new("thermal-label", "https://thermal-label.github.io/letratag/protocol/letratag-bt", "Independent BLE protocol reference (opcodes, raster packing, advertisement data) used to cross-check this project's framing"),
    ];

    private static string FormatVersion()
    {
        // AssemblyVersion is numeric-only, so a pre-release would look identical to its release;
        // the informational version keeps the suffix. The SDK appends "+<commit>" to it - drop that.
        var informational = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrEmpty(informational) ? "dev" : informational.Split('+')[0];
    }

    [RelayCommand]
    private async Task OpenLink(string url)
    {
        if (OpenLinkAsync != null)
        {
            await OpenLinkAsync(url);
        }
    }
}
