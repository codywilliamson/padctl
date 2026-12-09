using System.Text.Json;
using Padctl.Cli;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Protocol;

namespace Padctl.Features.Export;

sealed class ExportCommand(TextWriter output)
{
    public async Task<ExitCode> RunAsync(CancellationToken ct)
    {
        using var link = PadLink.Open();
        await link.QueryAsync(PadCommand.CONNECT, [], ct);
        try
        {
            var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
            var layout = PadReader.ToLayout(await PadReader.ReadAllAsync(link, info, ct));
            await output.WriteLineAsync(JsonSerializer.Serialize(layout, LayoutJson.Default.Layout));
        }
        finally
        {
            await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
        }

        return ExitCode.Success;
    }
}
