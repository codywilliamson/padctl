using System.Text.Json;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Shared;
using Padctl.Shared.Output;

namespace Padctl.Features.Export;

sealed record ExportOptions;

// stdout is the layout file itself, so there is no pretty variant: indented by default, one line with --json
sealed class ExportCommand(RunContext run, IPadPort pads)
{
    public async Task<ExitCode> RunAsync(ExportOptions options, CancellationToken ct)
    {
        var layout = (await PadReader.ReadSnapshotAsync(pads, ct, run.Reporter.Trace)).Layout;
        var shape = run.Mode == OutputMode.Json ? LayoutJson.Compact.Layout : LayoutJson.Default.Layout;
        Console.Out.WriteLine(JsonSerializer.Serialize(layout, shape));
        run.Summary = LayoutFile.Counts(layout);
        return ExitCode.Success;
    }
}