using Padctl.Cli;
using Padctl.Device;
using Padctl.Protocol;

namespace Padctl.Features.Listen;

sealed record ListenOptions(int Seconds, bool Passive);

sealed class ListenCommand(TextWriter output, TimeProvider clock)
{
    public async Task<ExitCode> RunAsync(ListenOptions options, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (options.Seconds > 0)
        {
            stop.CancelAfter(TimeSpan.FromSeconds(options.Seconds));
        }

        using var link = PadLink.Open();
        using var events = PadLink.OpenChannel(PadLink.EVENT_USAGE);
        if (!options.Passive)
        {
            await link.QueryAsync(PadCommand.CONNECT, [], ct);
        }

        await output.WriteLineAsync(options.Passive ? "listening (passive)" : "listening (connected)");
        await output.FlushAsync(ct);
        var started = clock.GetTimestamp();
        var report = new byte[events.InputLength];
        var count = 0;
        try
        {
            while (true)
            {
                await events.ReadAsync(report, stop.Token);
                var elapsed = clock.GetElapsedTime(started).TotalMilliseconds;
                var decoded = PadEvent.TryParse(report, out var padEvent)
                    ? $"layer {padEvent.Layer} key {padEvent.Key} kind {padEvent.Kind}"
                    : "undecoded";
                await output.WriteLineAsync($"{elapsed,9:0.0}ms  {decoded}  raw {Convert.ToHexStringLower(report)}");
                await output.FlushAsync(ct);
                count++;
            }
        }
        catch (OperationCanceledException)
        {
            // the timer or ctrl+c ended the capture
        }
        finally
        {
            if (!options.Passive)
            {
                await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
            }
        }

        await output.WriteLineAsync($"{count} events");
        return ExitCode.Success;
    }
}
