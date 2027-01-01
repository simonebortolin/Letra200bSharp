using System.Diagnostics;
using System.Runtime.InteropServices.JavaScript;

namespace Letra200bSharp.Avalonia.Browser;

/// <summary>
/// Printers through the browser's Web Bluetooth API. <c>wwwroot/webBluetooth.js</c> only forwards
/// calls to that API, which .NET can't reach by itself; the protocol stays here and in <see cref="LetraHelper"/>.
/// </summary>
internal sealed partial class WebBluetoothDeviceProvider : ILetraDeviceProvider
{
    private const string Module = "webBluetooth";
    private const string ServiceUuid = "be3dd650-2b3d-42f1-99c1-f0f749dd0678";
    private const string PrintRequestUuid = "be3dd651-2b3d-42f1-99c1-f0f749dd0678";
    private const string PrintReplyUuid = "be3dd652-2b3d-42f1-99c1-f0f749dd0678";

    /// <summary>
    /// Web Bluetooth neither reveals nor lets us request the MTU, so stay well below the native
    /// apps' size: 100 needs an MTU of 106, less than browsers normally negotiate.
    /// </summary>
    public int DefaultChunkSize => 100;

    public bool UsesPicker => true;

    public Task<bool> GetAvailabilityAsync() => IsAvailable();

    public async Task<IReadOnlyCollection<ILetraDevice>> FindDevicesAsync()
    {
        string? id = await RequestDevice("Letratag", ServiceUuid);
        return id == null ? [] : [new WebBluetoothDevice(id, GetName(id))];
    }

    private sealed class WebBluetoothDevice(string id, string name) : ILetraDevice
    {
        public string Id => id;
        public string Name => name;

        public async Task<LetraPrintResult> PrintAsync(List<byte[]> job)
        {
            var stopwatch = Stopwatch.StartNew();
            var monitor = new PrintReplyMonitor(job.Count);

            void OnReply(string hex)
            {
                Console.WriteLine($"[printer] {stopwatch.ElapsedMilliseconds} ms, {monitor.Sent}/{job.Count} packets sent: reply {hex}");
                monitor.OnNotification(Convert.FromHexString(hex));
            }

            void OnDisconnected() => monitor.Fail(new InvalidOperationException("The printer disconnected before confirming the print."));

            try
            {
                await Connect(id, ServiceUuid, PrintRequestUuid, PrintReplyUuid, OnReply, OnDisconnected);
                await Task.Delay(100); // Same pause as the native apps, after enabling notifications

                foreach (byte[] packet in job)
                {
                    // Already failed (no cassette, low battery...) or gone: no point in sending the rest.
                    if (monitor.IsDecided)
                    {
                        break;
                    }

                    monitor.CountPacket();
                    await Write(id, packet);
                    await Task.Delay(20);
                }

                var result = await monitor.WaitForResultAsync();

                // Only what was really sent, so that an interrupted job shows up as such.
                int sent = monitor.Sent;
                return result with { Stats = new LetraPrintStats(job.Take(sent).Sum(p => p.Length), sent, stopwatch.Elapsed, ServiceUuid, 0, false) };
            }
            finally
            {
                Disconnect(id);
            }
        }
    }

    [JSImport("isAvailable", Module)]
    private static partial Task<bool> IsAvailable();

    /// <returns>The chosen device's id, or <c>null</c> if the user closed the picker.</returns>
    [JSImport("requestDevice", Module)]
    private static partial Task<string?> RequestDevice(string namePrefix, string serviceUuid);

    [JSImport("getName", Module)]
    private static partial string GetName(string id);

    [JSImport("connect", Module)]
    private static partial Task Connect(string id, string serviceUuid, string requestUuid, string replyUuid,
        [JSMarshalAs<JSType.Function<JSType.String>>] Action<string> onReply,
        [JSMarshalAs<JSType.Function>] Action onDisconnected);

    [JSImport("write", Module)]
    private static partial Task Write(string id, byte[] packet);

    [JSImport("disconnect", Module)]
    private static partial void Disconnect(string id);
}
