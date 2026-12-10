using System.Diagnostics;
using Padctl.Cli;
using Padctl.Device;
using Padctl.Layouts;

namespace Padctl.Features.Show;

// path is a layout file to draw instead of asking the pad
sealed record ShowOptions(string? Path, bool Open);

sealed class ShowCommand(TextWriter output)
{
    const string CARD_FILE = "padctl-keys.html";

    public async Task<ExitCode> RunAsync(ShowOptions options, CancellationToken ct)
    {
        var layout = options.Path is null ? (await PadReader.ReadSnapshotAsync(ct)).Layout : LayoutFile.Load(options.Path);
        if (!options.Open)
        {
            await output.WriteAsync(TextGrid.Render(layout));
            return ExitCode.Success;
        }

        var card = Path.Combine(Path.GetTempPath(), CARD_FILE);
        await File.WriteAllTextAsync(card, HtmlCard.Render(layout), ct);
        using var browser = Process.Start(new ProcessStartInfo(card) { UseShellExecute = true });
        await output.WriteLineAsync($"opened {card}");
        return ExitCode.Success;
    }
}
