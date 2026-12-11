using System.Diagnostics;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Shared;
using Padctl.Shared.Json;
using Padctl.Shared.Output;

namespace Padctl.Features.Show;

// path is a layout file to draw instead of asking the pad
sealed record ShowOptions(string? Path, bool Open);

sealed class ShowCommand(RunContext run, IPadPort pads)
{
    const string CARD_FILE = "padctl-keys.html";

    public async Task<ExitCode> RunAsync(ShowOptions options, CancellationToken ct)
    {
        var layout = options.Path is null
            ? (await PadReader.ReadSnapshotAsync(pads, ct, run.Reporter.Trace)).Layout
            : LayoutFile.Load(options.Path, run.Env.CurrentDirectory);
        if (run.Mode == OutputMode.Json)
        {
            ResultOutput.Json(ShowResult.From(layout), PadctlJson.Readable.ShowResult);
        }
        else
        {
            foreach (var line in TextGrid.Lines(layout))
            {
                ResultOutput.Line(run, line);
            }
        }

        if (options.Open)
        {
            var card = Path.Combine(Path.GetTempPath(), CARD_FILE);
            await File.WriteAllTextAsync(card, HtmlCard.Render(layout), ct);
            using var browser = Process.Start(new ProcessStartInfo(card) { UseShellExecute = true });
            run.Reporter.Info($"opened {card}");
        }

        ResultOutput.Summarize(run, LayoutFile.Counts(layout));
        return ExitCode.Success;
    }
}