namespace Letra200bSharp
{
    /// <summary>
    /// Works out how one print job went from the "print reply" notifications that arrive while it is
    /// sent and afterwards. Shared by every Bluetooth stack.
    /// </summary>
    /// <remarks>
    /// The printer also reports 0 and 1 while the job is still being sent - 0 as soon as
    /// notifications are enabled. Those can't mean it's done, so they only count once every packet
    /// is out. Any other status is a definite outcome whenever it arrives.
    /// </remarks>
    public sealed class PrintReplyMonitor(int packetCount)
    {
        private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(10);

        /// <summary>How long to keep listening after an inconclusive status 0, in case a definite one follows.</summary>
        private static readonly TimeSpan IdleGracePeriod = TimeSpan.FromSeconds(3);

        private readonly TaskCompletionSource<byte> _reply = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _idle = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile int _sent;

        /// <summary>Packets sent so far.</summary>
        public int Sent => _sent;

        /// <summary>Whether the outcome is already known, making it pointless to send the rest of the job.</summary>
        public bool IsDecided => _reply.Task.IsCompleted;

        /// <summary>To be called just before each packet is written: the reply to the last one may arrive before the write returns.</summary>
        public void CountPacket() => _sent++;

        /// <summary>Handles a notification - "1B 52 &lt;status&gt;" (ESC 'R' &lt;status&gt;); anything else is ignored.</summary>
        public void OnNotification(byte[]? value)
        {
            if (value is not { Length: >= 3 } || value[0] != 0x1B || value[1] != 0x52)
            {
                return;
            }

            bool allSent = _sent == packetCount;
            byte status = value[2];
            if (status == 0)
            {
                if (allSent)
                {
                    _idle.TrySetResult();
                }
            }
            else if (status != 1 || allSent)
            {
                _reply.TrySetResult(status);
            }
        }

        /// <summary>Ends the job with an error, unless its outcome is already known.</summary>
        public void Fail(Exception exception) => _reply.TrySetException(exception);

        /// <summary>Waits for the outcome, once there is nothing left to send.</summary>
        public async Task<LetraPrintResult> WaitForResultAsync()
        {
            await WaitAsync(Task.WhenAny(_reply.Task, _idle.Task), ReplyTimeout);
            if (!_reply.Task.IsCompleted && _idle.Task.IsCompleted)
            {
                await WaitAsync(_reply.Task, IdleGracePeriod);
            }

            if (_idle.Task.IsCompleted && !_reply.Task.IsCompletedSuccessfully)
            {
                return LetraPrinter.InterpretStatusCode(0);
            }

            return _reply.Task.IsCompleted
                ? LetraPrinter.InterpretStatusCode(await _reply.Task)
                : new LetraPrintResult(null, false, Resources.Strings.PrintResult_Timeout);
        }

        /// <summary>Waits for <paramref name="task"/> to end in any way, or for the timeout, without leaving the timer running.</summary>
        private static async Task WaitAsync(Task task, TimeSpan timeout)
        {
            using var cts = new CancellationTokenSource();
            await Task.WhenAny(task, Task.Delay(timeout, cts.Token));
            cts.Cancel();
        }
    }
}
