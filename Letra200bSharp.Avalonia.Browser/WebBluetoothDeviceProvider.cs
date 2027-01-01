using System.Diagnostics;
using System.Runtime.InteropServices.JavaScript;
using Letra200bSharp.Resources;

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

    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How long to stay connected after an inconclusive status 0, in case a definite one follows.</summary>
    private static readonly TimeSpan IdleGracePeriod = TimeSpan.FromSeconds(3);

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
            var reply = new TaskCompletionSource<byte>();
            var idle = new TaskCompletionSource();
            int sent = 0;

            void OnReply(string hex)
            {
                // "1B 52 <status>" (ESC 'R' <status>).
                byte[] value = Convert.FromHexString(hex);
                Console.WriteLine($"[printer] {stopwatch.ElapsedMilliseconds} ms, {sent}/{job.Count} packets sent: reply {hex}");
                if (value.Length < 3 || value[0] != 0x1B || value[1] != 0x52)
                {
                    return;
                }

                // The printer also reports 0 and 1 while the job is still being sent. Those can't
                // mean it's done: stopping there would leave it with half a job, and nothing printed.
                bool allSent = sent == job.Count;
                if (value[2] == 0)
                {
                    if (allSent)
                    {
                        idle.TrySetResult();
                    }
                }
                else if (value[2] != 1 || allSent)
                {
                    reply.TrySetResult(value[2]);
                }
            }

            void OnDisconnected() => reply.TrySetException(new InvalidOperationException("The printer disconnected before confirming the print."));

            try
            {
                await Connect(id, ServiceUuid, PrintRequestUuid, PrintReplyUuid, OnReply, OnDisconnected);
                await Task.Delay(100); // Same pause as the native apps, after enabling notifications

                foreach (byte[] packet in job)
                {
                    // Already failed (no cassette, low battery...) or gone: no point in sending the rest.
                    if (reply.Task.IsCompleted)
                    {
                        break;
                    }

                    // Counted first: the reply to the last packet may arrive before Write returns.
                    sent++;
                    await Write(id, packet);
                    await Task.Delay(20);
                }

                await Task.WhenAny(reply.Task, idle.Task, Task.Delay(ReplyTimeout));
                if (!reply.Task.IsCompleted && idle.Task.IsCompleted)
                {
                    await Task.WhenAny(reply.Task, Task.Delay(IdleGracePeriod));
                }

                // Only what was really sent, so that an interrupted job shows up as such.
                var stats = new LetraPrintStats(job.Take(sent).Sum(p => p.Length), sent, stopwatch.Elapsed, ServiceUuid, 0, false);
                if (idle.Task.IsCompleted && !reply.Task.IsCompletedSuccessfully)
                {
                    return LetraPrinter.InterpretStatusCode(0) with { Stats = stats };
                }

                return reply.Task.IsCompleted
                    ? LetraPrinter.InterpretStatusCode(await reply.Task) with { Stats = stats }
                    : new LetraPrintResult(null, false, Strings.PrintResult_Timeout, stats);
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
