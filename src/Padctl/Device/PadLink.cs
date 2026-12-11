using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Device;

// request and reply on the keypad's command interface. trace gets every frame as hex
sealed class PadLink(IPadChannel channel, Action<string>? trace = null) : IDisposable
{
    public const ushort VENDOR_ID = 0x0483;
    public const ushort PRODUCT_ID = 0x5752;
    public const ushort VENDOR_USAGE_PAGE = 0xff00;
    public const ushort COMMAND_USAGE = 1;
    public const ushort EVENT_USAGE = 2;
    const byte STATUS_OK = 0;

    static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(2);

    public static PadLink Open(IPadPort port, Action<string>? trace = null) => new(port.Open(COMMAND_USAGE), trace);

    public async Task<byte[]> RequestAsync(byte command, byte[] data, CancellationToken ct)
    {
        var report = new byte[channel.OutputLength];
        Frame.Write(report, command, data);
        trace?.Invoke($"> {Convert.ToHexStringLower(report.AsSpan(1, data.Length + 3))}");
        await channel.WriteAsync(report, ct);

        var reply = new byte[channel.InputLength];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ReplyTimeout);
        try
        {
            await channel.ReadAsync(reply, timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw PadctlException.Device($"no reply to command 0x{command:x2} within {ReplyTimeout.TotalSeconds:0}s", "fix: unplug and replug the keypad");
        }

        if (!Frame.TryRead(reply, out _, out var payload))
        {
            throw PadctlException.Device($"reply to command 0x{command:x2} failed its checksum: {Convert.ToHexStringLower(reply.AsSpan(0, 16))}");
        }

        trace?.Invoke($"< {Convert.ToHexStringLower(reply.AsSpan(1, payload.Length + 3))}");
        return payload.ToArray();
    }

    // like RequestAsync, but a non-zero status byte is an error
    public async Task<byte[]> QueryAsync(byte command, byte[] data, CancellationToken ct)
    {
        var payload = await RequestAsync(command, data, ct);
        if (payload.Length == 0 || payload[0] != STATUS_OK)
        {
            throw PadctlException.Device($"command 0x{command:x2} was refused: {Convert.ToHexStringLower(payload)}");
        }

        return payload;
    }

    public void Dispose() => channel.Dispose();
}
