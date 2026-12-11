using Padctl.Device;
using Padctl.Protocol;
using Padctl.Shared;
using Padctl.Shared.Output;

namespace Padctl.Features.Doctor;

sealed record DoctorOptions;

// answers "why can't padctl reach my pad" without writing anything to it
sealed class DoctorCommand(RunContext run, IPadPort pads)
{
    const string USB_ID = "usb 0483:5752";
    const string NO_PAD = "no pad";

    public async Task<ExitCode> RunAsync(DoctorOptions options, CancellationToken ct)
    {
        var reporter = run.Reporter;
        reporter.Title("doctor", [new Fact("looking for", $"Vaydeer 9-key keypad, {USB_ID}")]);

        var checklist = new Checklist(reporter);
        PadLink? link = null;
        try
        {
            await checklist.CheckAsync("pad", scope =>
            {
                link = PadLink.Open(pads, reporter.Trace);
                scope.Detail = USB_ID;
                return Task.CompletedTask;
            });
            await checklist.CheckAsync("firmware", scope => link is null ? Skip(scope) : FirmwareAsync(link, scope, ct));
            await checklist.CheckAsync("events", scope => link is null ? Skip(scope) : Events(scope));
        }
        finally
        {
            link?.Dispose();
        }

        var ok = checklist.Problems == 0;
        var headline = ok ? "all checks passed" : $"{Durations.Plural(checklist.Problems, "problem")} found";
        run.Summary = headline;
        reporter.Finish(ok, headline, run.Elapsed);
        return ok ? ExitCode.Success : ExitCode.Failed;
    }

    static Task Skip(StepScope scope)
    {
        scope.Skip(NO_PAD);
        return Task.CompletedTask;
    }

    static async Task FirmwareAsync(PadLink link, StepScope scope, CancellationToken ct)
    {
        var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
        scope.Detail = $"{info.Firmware}, bootloader {info.Bootloader}, {info.LayerCount} of {info.MaxLayers} layers, {info.KeyCount} keys";
    }

    // the second vendor interface is where key presses arrive, `listen` needs it
    Task Events(StepScope scope)
    {
        using var events = pads.Open(PadLink.EVENT_USAGE);
        scope.Detail = "key events readable";
        return Task.CompletedTask;
    }
}