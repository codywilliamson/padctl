using Padctl.Cli;
using Padctl.Device;
using Padctl.Protocol;

namespace Padctl.Features.Info;

sealed class InfoCommand(TextWriter output, TextWriter? trace)
{
    public async Task<ExitCode> RunAsync(CancellationToken ct)
    {
        using var link = PadLink.Open(trace);
        var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
        await output.WriteLineAsync(
            $"keys {info.KeyCount}  firmware {info.Firmware}  bootloader {info.Bootloader}  " +
            $"layer {info.ActiveLayer}  layers {info.LayerCount} of {info.MaxLayers}");
        return ExitCode.Success;
    }
}
