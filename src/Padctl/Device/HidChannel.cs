using System.Runtime.InteropServices;
using Padctl.Cli;
using Padctl.Protocol;

namespace Padctl.Device;

// one open hid interface. every read and write is exactly one report
sealed class HidChannel(FileStream stream, HidInterface description) : IDisposable
{
    const int UNBUFFERED = 0;

    public int InputLength => description.InputLength;

    public int OutputLength => description.OutputLength;

    public static HidChannel Open(HidInterface description)
    {
        var writable = description.OutputLength > 0;
        var access = writable ? HidNative.GENERIC_READ | HidNative.GENERIC_WRITE : HidNative.GENERIC_READ;
        var handle = HidNative.CreateFile(
            description.Path, access, HidNative.FILE_SHARE_READ_WRITE, 0, HidNative.OPEN_EXISTING, HidNative.FILE_FLAG_OVERLAPPED, 0);
        if (handle.IsInvalid)
        {
            var error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            throw new PadException(
                $"can't open the keypad interface (win32 error {error})",
                "close the Vaydeer app if it's running, then try again",
                ExitCode.DeviceError);
        }

        var fileAccess = writable ? FileAccess.ReadWrite : FileAccess.Read;
        return new HidChannel(new FileStream(handle, fileAccess, UNBUFFERED, isAsync: true), description);
    }

    public async Task ReadAsync(byte[] report, CancellationToken ct) => await stream.ReadExactlyAsync(report, ct);

    public async Task WriteAsync(byte[] report, CancellationToken ct) => await stream.WriteAsync(report, ct);

    public void Dispose() => stream.Dispose();
}
