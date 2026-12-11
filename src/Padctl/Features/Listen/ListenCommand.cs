using Padctl.Device;
using Padctl.Protocol;
using Padctl.Shared;
using Padctl.Shared.Json;
using Padctl.Shared.Output;

namespace Padctl.Features.Listen;

// seconds 0 listens until ctrl+c. passive skips the connect command
sealed record ListenOptions(int Seconds, bool Passive);

// layer, key and kind are missing when the report was not a key event. raw is the whole report as hex
sealed record ListenEvent(double Ms, int? Layer, int? Key, int? Kind, string Raw);

sealed class ListenCommand(RunContext run, IPadPort pads)
{
    public async Task<ExitCode> RunAsync(ListenOptions options, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (options.Seconds > 0)
        {
            stop.CancelAfter(TimeSpan.FromSeconds(options.Seconds));
        }

        using var link = PadLink.Open(pads, run.Reporter.Trace);
        using var events = pads.Open(PadLink.EVENT_USAGE);
        if (!options.Passive)
        {
            await link.QueryAsync(PadCommand.CONNECT, [], ct);
        }

        run.Reporter.Info(options.Passive ? "listening (passive)" : "listening (connected)");
        var clock = run.Env.Clock;
        var started = clock.GetTimestamp();
        var report = new byte[events.InputLength];
        var count = 0;
        try
        {
            while (true)
            {
                await events.ReadAsync(report, stop.Token);
                Write(ToEvent(clock.GetElapsedTime(started).TotalMilliseconds, report));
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

        if (run.Mode != OutputMode.Json)
        {
            Console.Out.WriteLine($"events {count}");
        }

        run.Summary = Durations.Plural(count, "event");
        return ExitCode.Success;
    }

    static ListenEvent ToEvent(double ms, byte[] report)
    {
        var raw = Convert.ToHexStringLower(report);
        var rounded = Math.Round(ms, 1);
        return PadEvent.TryParse(report, out var padEvent)
            ? new ListenEvent(rounded, padEvent.Layer, padEvent.Key, padEvent.Kind, raw)
            : new ListenEvent(rounded, null, null, null, raw);
    }

    // flushed per event so a pipe sees each key as it happens
    void Write(ListenEvent e)
    {
        if (run.Mode == OutputMode.Json)
        {
            ResultOutput.Json(e, PadctlJson.Readable.ListenEvent);
        }
        else
        {
            var decoded = e.Layer is null ? "undecoded" : $"layer {e.Layer} key {e.Key} kind {e.Kind}";
            Console.Out.WriteLine(FormattableString.Invariant($"event {e.Ms:0.0} {decoded} raw {e.Raw}"));
        }

        Console.Out.Flush();
    }
}