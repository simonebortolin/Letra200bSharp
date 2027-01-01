using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Letra200bSharp;
using Letra200bSharp.Avalonia.Resources;
using Letra200bSharp.Avalonia.Services;
using CascadiaUI.Toasts;

namespace Letra200bSharp.Avalonia.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    /// <summary>Indexes of the TabControl's tabs in <c>MainView.axaml</c> - used by <see cref="HistoryTabViewModel"/> to jump to the right tab after "Reprint".</summary>
    public const int ImageTabIndex = 0;
    public const int TextTabIndex = 1;
    public const int BarcodeTabIndex = 2;
    public const int QrTabIndex = 3;
    public const int DrawTabIndex = 4;
    public const int DinRailTabIndex = 5;
    public const int ComposeTabIndex = 6;
    public const int HistoryTabIndex = 7;
    public const int AboutTabIndex = 8;

    public ObservableCollection<ILetraDevice> Devices { get; } = new();

    [ObservableProperty]
    public partial int SelectedTabIndex { get; set; }

    [ObservableProperty]
    public partial ILetraDevice? SelectedDevice { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    /// <summary>Bound to the <c>ToastHost</c> in <c>MainView.axaml</c> so status messages
    /// (see <see cref="ReportStatus"/>) show up as toasts.</summary>
    public ToastManager ToastManager { get; } = new();

    [ObservableProperty]
    public partial bool IsStatsPanelVisible { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatsDisplayText))]
    public partial string? LastPrintKind { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatsDisplayText))]
    public partial LetraPrintResult? LastPrintResult { get; set; }

    /// <summary>
    /// A YouTube "stats for nerds"-style dump of the last print attempt's protocol-level numbers
    /// (see <see cref="LetraPrintStats"/>) - purely for curiosity, not shown anywhere else.
    /// </summary>
    public string? StatsDisplayText
    {
        get
        {
            if (LastPrintResult is not { Stats: { } stats } result)
            {
                return null;
            }

            return string.Join(Environment.NewLine,
                $"Job:          {LastPrintKind}",
                $"Result:       {(result.Printed ? "printed" : "failed")} (status {result.StatusCode?.ToString() ?? "none"})",
                $"Bytes sent:   {stats.TotalBytes} B across {stats.PacketCount} packet{(stats.PacketCount == 1 ? "" : "s")}",
                $"Elapsed:      {stats.Elapsed.TotalMilliseconds:0} ms",
                $"Service UUID: {stats.ServiceUuid}",
                stats.RequestedMtu == 0
                    ? "MTU:          chosen by the browser, not readable"
                    : $"MTU:          {stats.RequestedMtu} requested, {(stats.MtuNegotiated ? "negotiated" : "not confirmed")}");
        }
    }

    private readonly PrintHistoryService _historyService = new();
    private readonly SymbolLibraryService _symbolLibrary = new();
    private readonly IRenderHelper _renderHelper = new RenderHelper();
    private readonly CompositionService _compositionService;
    private readonly LetraHelper _letraHelper;
    private readonly ILetraDeviceProvider _deviceProvider = App.DeviceProvider;

    private const string ChunkSizeStorageName = "chunk-size";

    /// <summary>Whether the user picks the printer from a dialog of the platform's own - see <see cref="ILetraDeviceProvider.UsesPicker"/>.</summary>
    public bool UsesPicker => _deviceProvider.UsesPicker;

    public string FindDevicesText => UsesPicker ? Strings.MainView_ChoosePrinterButton : Strings.MainView_RefreshButton;

    /// <summary>The browser has no emoji font to draw 🤓 with.</summary>
    public string StatsButtonText => OperatingSystem.IsBrowser() ? "Stats" : "🤓";

    public decimal MaxChunkSize => LetraHelper.MaxChunkSize;

    /// <summary>
    /// Bytes per Bluetooth packet (see <see cref="LetraHelper.ChunkSize"/>). Only offered where the
    /// app can neither raise nor read the MTU, so that the cautious default can be sped up by hand.
    /// </summary>
    public decimal? ChunkSize
    {
        get => _letraHelper.ChunkSize;
        set
        {
            if (value is not { } size || size < 1 || size > LetraHelper.MaxChunkSize || (int)size == _letraHelper.ChunkSize)
            {
                return;
            }

            _letraHelper.ChunkSize = (int)size;
            AppStorage.Current.Write(ChunkSizeStorageName, _letraHelper.ChunkSize.ToString());
            OnPropertyChanged();
        }
    }

    public ImageTabViewModel Image { get; }
    public TextTabViewModel Text { get; }
    public BarcodeTabViewModel Barcode { get; }
    public QrTabViewModel Qr { get; }
    public DrawTabViewModel Draw { get; }
    public DinRailTabViewModel DinRail { get; }
    public ComposeTabViewModel Compose { get; }
    public HistoryTabViewModel History { get; }
    public AboutTabViewModel About { get; }

    public MainViewModel()
    {
        _letraHelper = new LetraHelper(_renderHelper, InitialChunkSize());
        _compositionService = new CompositionService(_renderHelper);

        Image = new ImageTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("Image", result));
        Text = new TextTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("Text", result));
        Barcode = new BarcodeTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("Barcode", result));
        Qr = new QrTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("2D Code", result));
        Draw = new DrawTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _symbolLibrary, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("Draw", result));
        DinRail = new DinRailTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _renderHelper, _letraHelper, result => RecordPrintStats("DinRail", result));
        Compose = new ComposeTabViewModel(() => SelectedDevice, ReportStatus, _historyService, _compositionService, _renderHelper, _letraHelper, result => RecordPrintStats("Compose", result));
        History = new HistoryTabViewModel(_historyService, Text, Barcode, Qr, Draw, DinRail, Compose, index => SelectedTabIndex = index);
        About = new AboutTabViewModel();

        // A browser refuses to open its device picker unless the user asked for it with a click.
        if (!UsesPicker)
        {
            _ = RefreshDevicesAsync();
        }
    }

    private int InitialChunkSize() =>
        UsesPicker && int.TryParse(AppStorage.Current.Read(ChunkSizeStorageName), out int saved) && saved is >= 1 and <= LetraHelper.MaxChunkSize
            ? saved
            : _deviceProvider.DefaultChunkSize;

    /// <summary>
    /// Updates the "stats for nerds" panel with the outcome of any print attempt that got far
    /// enough to produce <see cref="LetraPrintStats"/> - including failed ones (a timeout or a
    /// bad status code is exactly the kind of thing worth seeing the raw numbers for).
    /// </summary>
    private void RecordPrintStats(string kind, LetraPrintResult result)
    {
        if (result.Stats == null)
        {
            return;
        }

        LastPrintKind = kind;
        LastPrintResult = result;
    }

    /// <summary>Shows <paramref name="message"/> as a toast - errors get the Error styling and
    /// stick around a bit longer, since those are worth a little longer to read. Clicking a
    /// toast dismisses it.</summary>
    private void ReportStatus(string message, bool isError)
    {
        ToastManager.Show(
            isError ? Strings.Toast_ErrorTitle : Strings.Toast_SuccessTitle,
            message,
            isError ? ToastSeverity.Error : ToastSeverity.Success,
            TimeSpan.FromSeconds(isError ? 7 : 4));
    }

    [RelayCommand]
    private async Task RefreshDevicesAsync()
    {
        IsRefreshing = true;
        try
        {
            // A picker adds one printer at a time, and may be cancelled: keep the ones already there.
            if (!UsesPicker)
            {
                Devices.Clear();
            }

            // With the radio off (or no adapter at all) a scan either just comes back empty -
            // indistinguishable from "printer not nearby" - or, on Windows, throws a bare
            // "Element not found", so check up front and say what's actually wrong.
            if (!await _deviceProvider.GetAvailabilityAsync())
            {
                ReportStatus(Strings.MainView_BluetoothUnavailable, true);
                return;
            }

            var devices = await _deviceProvider.FindDevicesAsync();
            foreach (var device in devices)
            {
                if (!Devices.Any(it => it.Id == device.Id))
                {
                    Devices.Add(device);
                }
            }

            if (UsesPicker)
            {
                // The user already chose it in the picker - don't make them select it again here.
                SelectedDevice = Devices.FirstOrDefault(it => devices.Any(d => d.Id == it.Id)) ?? SelectedDevice;
            }
            else if (devices.Count == 0)
            {
                ReportStatus(Strings.MainView_NoPrinterFound, true);
            }
        }
        catch (Exception ex)
        {
            // The radio may have been switched off mid-scan - same story as above.
            bool available;
            try
            {
                available = await _deviceProvider.GetAvailabilityAsync();
            }
            catch
            {
                available = false;
            }

            ReportStatus(available ? ex.Message : Strings.MainView_BluetoothUnavailable, true);
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
