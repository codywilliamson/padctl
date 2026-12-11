namespace Padctl.Device;

// one open interface of the pad. every read and write is exactly one report
interface IPadChannel : IDisposable
{
    int InputLength { get; }

    int OutputLength { get; }

    Task ReadAsync(byte[] report, CancellationToken ct);

    Task WriteAsync(byte[] report, CancellationToken ct);
}

// where pads come from: usb hid in the exe, a fake in the tests
interface IPadPort
{
    IPadChannel Open(ushort usage);
}
