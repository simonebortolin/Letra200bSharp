using CommandLine;
using CommandLine.Text;
using Letra200bSharp;
using Letra200bSharp.Avalonia.Services;

namespace Letra200bSharp.Avalonia.Desktop;

[Verb("list-devices", HelpText = "Scan for nearby Dymo LetraTag 200B printers.")]
internal class ListDevicesOptions
{
}

/// <summary>Options shared by every verb that prints.</summary>
internal abstract class PrintOptions
{
    [Option("address", Required = true, HelpText = "Bluetooth address (or id) of the printer.")]
    public required string Address { get; set; }

    [Option("chunk-size", HelpText = "Diagnostic: body bytes per Bluetooth packet, 1-509 (default 300). Use MTU - 6 to fit a low MTU, e.g. 179 for MTU 185 or 17 for MTU 23. Also prints transfer statistics.")]
    public int? ChunkSize { get; set; }
}

[Verb("image", HelpText = "Print an image file.")]
internal class ImageOptions : PrintOptions
{
    [Option("path", Required = true, HelpText = "Path to the image file.")]
    public required string Path { get; set; }

    [Option("no-cut", HelpText = "The image already accounts for the printer's unprintable top/bottom row (see PrepareBitmap).")]
    public bool NoCut { get; set; }

    [Option("pre-rendered", HelpText = "The image was already thresholded/sized externally (e.g. ImageMagick); skip the auto-rescale heuristic used for arbitrary photos.")]
    public bool PreRendered { get; set; }
}

[Verb("text", HelpText = "Print text.")]
internal class TextOptions : PrintOptions
{
    [Option("line1", Required = true, HelpText = "First line of text.")]
    public required string Line1 { get; set; }

    [Option("line2", HelpText = "Second line of text (ignored for size L/XL or the Vertical style).")]
    public string? Line2 { get; set; }

    [Option("font", Default = "Arial", HelpText = "Font family name.")]
    public string Font { get; set; } = "Arial";

    [Option("size", Default = LetraHelper.LabelTextSize.M, HelpText = "XS, S, M, L, or XL.")]
    public LetraHelper.LabelTextSize Size { get; set; }

    [Option("style", Default = LetraHelper.TextStyle.Normal, HelpText = "Normal, Outline, Shadow, or Vertical.")]
    public LetraHelper.TextStyle Style { get; set; }

    [Option("box", Default = LetraHelper.TextBoxStyle.None, HelpText = "None, Underline, Square, Pointed, Rounded, Edged, Crocodile, Heart, Star, Flower, or Ribbon (ignored for size XL).")]
    public LetraHelper.TextBoxStyle Box { get; set; }

    [Option("uppercase", HelpText = "Render the text in all uppercase.")]
    public bool UpperCase { get; set; }

    [Option("width-scale", Default = 1f, HelpText = "Horizontal glyph stretch factor.")]
    public float WidthScale { get; set; }

    [Option("bold", HelpText = "Bold weight - independent of --italic/--underline/--strikethrough, combines freely with any of them and with --style.")]
    public bool Bold { get; set; }

    [Option("italic", HelpText = "Italic slant - combines freely with --bold/--underline/--strikethrough and --style.")]
    public bool Italic { get; set; }

    [Option("underline", HelpText = "Underline each line of text.")]
    public bool Underline { get; set; }

    [Option("strikethrough", HelpText = "Strike through each line of text.")]
    public bool Strikethrough { get; set; }

    [Option("letter-spacing", Default = 0f, HelpText = "Extra gap after every glyph, as a fraction of the em size (0 = normal spacing) - independent of --width-scale, which stretches glyphs instead of spacing them apart.")]
    public float LetterSpacing { get; set; }

    [Option("frame-top", Default = 0, HelpText = "Extra margin (printer dots) above the --box frame.")]
    public int FrameTop { get; set; }

    [Option("frame-bottom", Default = 0, HelpText = "Extra margin (printer dots) below the --box frame.")]
    public int FrameBottom { get; set; }

    [Option("frame-left", Default = 0, HelpText = "Extra margin (printer dots) left of the --box frame.")]
    public int FrameLeft { get; set; }

    [Option("frame-right", Default = 0, HelpText = "Extra margin (printer dots) right of the --box frame.")]
    public int FrameRight { get; set; }

    [Option("no-cut", HelpText = "See PrepareBitmap - the rendered text already accounts for the printer's unprintable top/bottom row.")]
    public bool NoCut { get; set; }
}

[Verb("barcode", HelpText = "Print a 1D barcode.")]
internal class BarcodeOptions : PrintOptions
{
    [Option("data", Required = true, HelpText = "Barcode content.")]
    public required string Data { get; set; }

    [Option("symbology", Default = LetraHelper.BarcodeSymbology.Auto, HelpText = "Auto (guesses from the data's shape/checksum), Code128, Code39, Codabar, Itf, Ean13, Ean8, UpcA, or UpcE.")]
    public LetraHelper.BarcodeSymbology Symbology { get; set; }

    [Option("no-cut", HelpText = "See PrepareBitmap - the rendered barcode already accounts for the printer's unprintable top/bottom row.")]
    public bool NoCut { get; set; }

    [Option("caption-position", Default = LetraHelper.CaptionPosition.None, HelpText = "None, Below, or Above - prints the barcode's own data as a small caption alongside the bars.")]
    public LetraHelper.CaptionPosition CaptionPosition { get; set; }

    [Option("caption-font", Default = "Arial", HelpText = "Font family for the caption (bold, ignored if caption-position is None).")]
    public string CaptionFont { get; set; } = "Arial";

    [Option("caption-size", Default = LetraHelper.CaptionSize.M, HelpText = "S, M, or L - how much of the printable height the caption takes up.")]
    public LetraHelper.CaptionSize CaptionSize { get; set; }

    [Option("caption-align", Default = LetraHelper.TextAlign.Center, HelpText = "Left, Center, or Right - alignment between the caption and the bars, whichever ends up narrower.")]
    public LetraHelper.TextAlign CaptionAlign { get; set; }
}

[Verb("qr", HelpText = "Print a 2D matrix code (QR, Micro QR, rMQR, or Data Matrix).")]
internal class QrOptions : PrintOptions
{
    [Option("data", Required = true, HelpText = "Code content.")]
    public required string Data { get; set; }

    [Option("symbology", Default = LetraHelper.TwoDSymbology.Auto, HelpText = "Auto (least tape while staying scannable), QrCode, MicroQrCode, RectangularMicroQrCode, or DataMatrix. Note: on this printer a full QR is always near the practical scanning limit - prefer rMQR or Micro QR.")]
    public LetraHelper.TwoDSymbology Symbology { get; set; }
}

[Verb("print-symbol", HelpText = "Print a symbol previously saved from the GUI's Draw tab symbol library.")]
internal class PrintSymbolOptions : PrintOptions
{
    [Option("name", Required = true, HelpText = "Name of the saved symbol (case-insensitive) - see the Draw tab's symbol library.")]
    public required string Name { get; set; }
}

[Verb("din", HelpText = "Print a DIN rail label strip - one or more text segments, each sized to a number of 18mm DIN modules, printed as a single continuous label.")]
internal class DinOptions : PrintOptions
{
    [Option("label", Required = true, Min = 1, HelpText = "One label segment as \"text=modules\" (modules = how many 18mm DIN modules wide, e.g. \"Generale=2\"). Repeat for multiple segments in the strip.")]
    public required IEnumerable<string> Labels { get; set; }

    [Option("font", Default = "Arial", HelpText = "Font family name.")]
    public string Font { get; set; } = "Arial";

    [Option("style", Default = LetraHelper.TextStyle.Normal, HelpText = "Normal, Outline, or Shadow (Vertical isn't supported for DIN rail labels).")]
    public LetraHelper.TextStyle Style { get; set; }

    [Option("bold", HelpText = "Bold weight - independent of --italic, combines freely with it and with --style.")]
    public bool Bold { get; set; }

    [Option("italic", HelpText = "Italic slant - combines freely with --bold and --style.")]
    public bool Italic { get; set; }

    [Option("align", Default = LetraHelper.TextAlign.Center, HelpText = "Left, Center, or Right.")]
    public LetraHelper.TextAlign Align { get; set; }

    [Option("sizing", Default = LetraHelper.DinRailSizing.MaxPerLabel, HelpText = "Uniform (every segment rendered at the same, shared scale) or MaxPerLabel (each segment independently as large as it can be).")]
    public LetraHelper.DinRailSizing Sizing { get; set; }

    [Option("uppercase", HelpText = "Render every label in all uppercase.")]
    public bool UpperCase { get; set; }

    [Option("no-separators", HelpText = "Don't print a vertical separator line between adjacent segments.")]
    public bool NoSeparators { get; set; }

    [Option("no-cut", HelpText = "See PrepareBitmap - the rendered strip already accounts for the printer's unprintable top/bottom row.")]
    public bool NoCut { get; set; }
}

/// <summary>
/// The headless counterpart of the Image/Text/Barcode/2D Code/DIN Rail tabs in the Avalonia GUI -
/// one verb per tab, exposing the same <see cref="LetraHelper"/> options. Replaces the old,
/// image-only letra200bsharp.Console project.
/// </summary>
internal static class Cli
{
    private static ILetraHelper CreateHelper(PrintOptions o)
    {
        if (o.ChunkSize is < 1 or > LetraHelper.MaxChunkSize)
        {
            throw new ArgumentException($"--chunk-size must be between 1 and {LetraHelper.MaxChunkSize}.");
        }

        return new LetraHelper(new RenderHelper(), o.ChunkSize ?? LetraHelper.DefaultChunkSize);
    }

    /// <returns>
    /// The process exit code, or <c>null</c> if <paramref name="args"/> didn't start with one
    /// of our verbs at all (<see cref="BadVerbSelectedError"/>/<see cref="NoVerbSelectedError"/>)
    /// - e.g. an Avalonia-specific flag - in which case the caller should launch the GUI with
    /// <paramref name="args"/> instead of treating this as a CLI usage error.
    /// </returns>
    public static async Task<int?> RunAsync(string[] args)
    {
        // Parser.Default auto-prints help/error text to Console.Out as a side effect of
        // parsing, before we get a chance to decide whether this is even one of our verbs -
        // that would print a spurious "not recognized" error for args meant for the GUI (e.g.
        // an Avalonia-specific flag). Suppress that and print it ourselves, only once we know
        // this really was a CLI invocation.
        var parser = new Parser(cfg =>
        {
            cfg.HelpWriter = null;
            cfg.AutoHelp = true;
            cfg.AutoVersion = true;
        });
        var parserResult = parser.ParseArguments<ListDevicesOptions, ImageOptions, TextOptions, BarcodeOptions, QrOptions, PrintSymbolOptions, DinOptions>(args);

        if (parserResult is NotParsed<object> notParsed)
        {
            if (notParsed.Errors.All(e => e is BadVerbSelectedError or NoVerbSelectedError))
            {
                return null;
            }

            Console.WriteLine(HelpText.AutoBuild(parserResult));
            bool isHelpOrVersion = notParsed.Errors.Any(e => e is HelpRequestedError or HelpVerbRequestedError or VersionRequestedError);
            return isHelpOrVersion ? 0 : 1;
        }

        return await parserResult.MapResult(
            (ListDevicesOptions o) => RunListDevicesAsync(),
            (ImageOptions o) => RunImageAsync(o),
            (TextOptions o) => RunTextAsync(o),
            (BarcodeOptions o) => RunBarcodeAsync(o),
            (QrOptions o) => RunQrAsync(o),
            (PrintSymbolOptions o) => RunPrintSymbolAsync(o),
            (DinOptions o) => RunDinAsync(o),
            errs => Task.FromResult(1));
    }

    private static async Task<int> RunListDevicesAsync()
    {
        try
        {
            var devices = await LetraPrinter.ScanForDevicesAsync();
            if (devices.Count == 0)
            {
                Console.WriteLine("No Dymo LetraTag 200B found.");
                return 1;
            }

            foreach (var device in devices)
            {
                Console.WriteLine($"{device.Id}\t{device.Name}");
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunImageAsync(ImageOptions o)
    {
        try
        {
            var imageBytes = await File.ReadAllBytesAsync(o.Path);
            var job = CreateHelper(o).CreateJob(imageBytes, o.NoCut, o.PreRendered);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunTextAsync(TextOptions o)
    {
        try
        {
            // Mirrors TextTabViewModel.ComposedText: a second line only makes sense with a
            // size/style that leaves room for it.
            bool line2Allowed = o.Style != LetraHelper.TextStyle.Vertical && o.Size != LetraHelper.LabelTextSize.L && o.Size != LetraHelper.LabelTextSize.XL;
            string text = line2Allowed && !string.IsNullOrEmpty(o.Line2)
                ? o.Line1 + Environment.NewLine + o.Line2
                : o.Line1;

            var formatting = new LetraHelper.TextFormatting(o.Bold, o.Italic, o.Underline, o.Strikethrough, o.LetterSpacing);
            var frameSpacing = new LetraHelper.FrameSpacing(o.FrameTop, o.FrameBottom, o.FrameLeft, o.FrameRight);
            var job = CreateHelper(o).CreateJob(text, o.Font, o.Size, o.Style, o.UpperCase, o.WidthScale, o.Box, noCut: o.NoCut, formatting: formatting, frameSpacing: frameSpacing);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunBarcodeAsync(BarcodeOptions o)
    {
        try
        {
            var caption = new LetraHelper.CaptionOptions(o.CaptionPosition, o.CaptionFont, o.CaptionSize, o.CaptionAlign);
            var job = CreateHelper(o).CreateJob(o.Data, o.Symbology, o.NoCut, caption);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunQrAsync(QrOptions o)
    {
        try
        {
            var job = CreateHelper(o).CreateJob(o.Data, o.Symbology);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunPrintSymbolAsync(PrintSymbolOptions o)
    {
        try
        {
            var library = new SymbolLibraryService();
            var symbol = library.FindByName(o.Name);
            if (symbol == null)
            {
                Console.WriteLine($"Error: no saved symbol named \"{o.Name}\".");
                return 1;
            }

            var job = CreateHelper(o).CreateJob(symbol.PixelPng, noCut: false, preRendered: true);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunDinAsync(DinOptions o)
    {
        try
        {
            var rows = new List<(string Text, decimal Modules)>();
            foreach (var label in o.Labels)
            {
                int separatorIndex = label.LastIndexOf('=');
                if (separatorIndex < 0 || !decimal.TryParse(label[(separatorIndex + 1)..], out var modules))
                {
                    Console.WriteLine($"Error: --label \"{label}\" isn't in the \"text=modules\" format (e.g. \"Generale=2\").");
                    return 1;
                }

                rows.Add((label[..separatorIndex], modules));
            }

            var formatting = new LetraHelper.TextFormatting(o.Bold, o.Italic);
            var job = CreateHelper(o).CreateDinRailRowJob(rows, o.Font, o.Style, o.UpperCase, o.Align, o.Sizing, showSeparators: !o.NoSeparators, o.NoCut, formatting);
            return await PrintAsync(o, job);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> PrintAsync(PrintOptions o, List<byte[]> job)
    {
        var result = await LetraPrinter.PrintAsync(o.Address, job);
        Console.WriteLine(result.Printed ? $"Printed: {result.Message}" : $"Error: {result.Message}");
        if (o.ChunkSize.HasValue && result.Stats is { } stats)
        {
            Console.WriteLine($"{stats.TotalBytes} bytes in {stats.PacketCount} packets (largest {job.Max(p => p.Length)} bytes), {stats.Elapsed.TotalSeconds:F1} s");
        }
        return result.Printed ? 0 : 1;
    }
}
