using Padctl.Cli;
using Padctl.Protocol;

namespace Padctl.Device;

// request and reply on the keypad's command interface
sealed class PadLink(HidChannel channel, TextWriter? trace = null) : IDisposable
{
    public const ushort VENDOR_ID = 0x0483;
    public const ushort PRODUCT_ID = 0x5752;
    public const ushort VENDOR_USAGE_PAGE = 0xff00;
    public const ushort COMMAND_USAGE = 1;
    public const ushort EVENT_USAGE = 2;
    const byte STATUS_OK = 0;

    static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(2);

    public static HidChannel OpenChannel(ushort usage)
    {
        var interfaces = HidInterfaces.Find(VENDOR_ID, PRODUCT_ID);
        foreach (var candidate in interfaces)
        {
            if (candidate.UsagePage == VENDOR_USAGE_PAGE && candidate.Usage == usage)
            {
                return HidChannel.Open(candidate);
            }
        }

        throw new PadException(
            interfaces.Count == 0 ? "keypad not found" : $"keypad found but vendor interface {usage} is missing",
            "plug in the Vaydeer 9-key keypad (usb 0483:5752)",
            ExitCode.DeviceNotFound);
    }

    public static PadLink Open(TextWriter? trace = null) => new(OpenChannel(COMMAND_USAGE), trace);

    public async Task<byte[]> RequestAsync(byte command, byte[] data, CancellationToken ct)
    {
        var report = new byte[channel.OutputLength];
        Frame.Write(report, command, data);
        trace?.WriteLine($"> {Convert.ToHexStringLower(report.AsSpan(1, data.Length + 3))}");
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
            throw new PadException($"no reply to command 0x{command:x2} within {ReplyTimeout.TotalSeconds:0}s", "unplug and replug the keypad");
        }

        if (!Frame.TryRead(reply, out _, out var payload))
        {
            throw new PadException($"reply to command 0x{command:x2} failed its checksum: {Convert.ToHexStringLower(reply.AsSpan(0, 16))}");
        }

        trace?.WriteLine($"< {Convert.ToHexStringLower(reply.AsSpan(1, payload.Length + 3))}");
        return payload.ToArray();
    }

    // like RequestAsync, but a non-zero status byte is an error
    public async Task<byte[]> QueryAsync(byte command, byte[] data, CancellationToken ct)
    {
        var payload = await RequestAsync(command, data, ct);
        if (payload.Length == 0 || payload[0] != STATUS_OK)
        {
            throw new PadException($"command 0x{command:x2} was refused: {Convert.ToHexStringLower(payload)}");
        }

        return payload;
    }

    public void Dispose() => channel.Dispose();
}
