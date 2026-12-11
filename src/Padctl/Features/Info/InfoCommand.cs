using Padctl.Device;
using Padctl.Protocol;
using Padctl.Shared;
using Padctl.Shared.Json;
using Padctl.Shared.Output;

namespace Padctl.Features.Info;

sealed record InfoOptions;

sealed record PadInfo(int Keys, string Firmware, string Bootloader, int ActiveLayer, int Layers, int MaxLayers);

sealed class InfoCommand(RunContext run, IPadPort pads)
{
    public async Task<ExitCode> RunAsync(InfoOptions options, CancellationToken ct)
    {
        using var link = PadLink.Open(pads, run.Reporter.Trace);
        var product = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
        var info = new PadInfo(product.KeyCount, product.Firmware, product.Bootloader, product.ActiveLayer, product.LayerCount, product.MaxLayers);
        if (run.Mode == OutputMode.Json)
        {
            ResultOutput.Json(info, PadctlJson.Readable.PadInfo);
        }
        else
        {
            ResultOutput.Fact(run, "keys", info.Keys.ToString());
            ResultOutput.Fact(run, "firmware", info.Firmware);
            ResultOutput.Fact(run, "bootloader", info.Bootloader);
            ResultOutput.Fact(run, "active_layer", info.ActiveLayer.ToString());
            ResultOutput.Fact(run, "layers", info.Layers.ToString());
            ResultOutput.Fact(run, "max_layers", info.MaxLayers.ToString());
        }

        ResultOutput.Summarize(run, $"{Durations.Plural(info.Keys, "key")}, firmware {info.Firmware}");
        return ExitCode.Success;
    }
}