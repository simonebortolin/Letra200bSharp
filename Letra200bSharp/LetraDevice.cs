namespace Letra200bSharp
{
    /// <summary>A printer the user can pick and print to, whatever Bluetooth stack is behind it.</summary>
    public interface ILetraDevice
    {
        string Id { get; }
        string Name { get; }

        /// <summary>Streams a job built by <see cref="LetraHelper"/> to the printer and waits for its reply.</summary>
        Task<LetraPrintResult> PrintAsync(List<byte[]> job);
    }

    /// <summary>Finds printers on the current platform.</summary>
    public interface ILetraDeviceProvider
    {
        /// <summary>
        /// Body bytes per packet that are safe to start from on this platform - see
        /// <see cref="LetraHelper.ChunkSize"/>.
        /// </summary>
        int DefaultChunkSize { get; }

        /// <summary>
        /// Whether finding a printer means the user picking one from a dialog, as in a browser:
        /// it then only works in response to a click, and each search yields at most one device.
        /// </summary>
        bool UsesPicker { get; }

        Task<bool> GetAvailabilityAsync();

        Task<IReadOnlyCollection<ILetraDevice>> FindDevicesAsync();
    }
}
