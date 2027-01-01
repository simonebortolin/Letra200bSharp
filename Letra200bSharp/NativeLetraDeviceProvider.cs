using InTheHand.Bluetooth;

namespace Letra200bSharp
{
    /// <summary>Windows, Linux and Android printers, through InTheHand.BluetoothLE.</summary>
    public sealed class NativeLetraDeviceProvider : ILetraDeviceProvider
    {
        public int DefaultChunkSize => LetraHelper.DefaultChunkSize;

        public bool UsesPicker => false;

        public Task<bool> GetAvailabilityAsync() => Bluetooth.GetAvailabilityAsync();

        public async Task<IReadOnlyCollection<ILetraDevice>> FindDevicesAsync() =>
            (await LetraPrinter.ScanForDevicesAsync()).Select(d => new NativeLetraDevice(d)).ToList();

        private sealed class NativeLetraDevice(BluetoothDevice device) : ILetraDevice
        {
            public string Id => device.Id;
            public string Name => device.Name;
            public Task<LetraPrintResult> PrintAsync(List<byte[]> job) => LetraPrinter.PrintAsync(device, job);
        }
    }
}
