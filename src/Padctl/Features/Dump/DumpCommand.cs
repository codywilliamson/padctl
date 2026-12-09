using Padctl.Cli;
using Padctl.Device;
using Padctl.Protocol;

namespace Padctl.Features.Dump;

sealed class DumpCommand(TextWriter output, TextWriter? trace)
{
    public async Task<ExitCode> RunAsync(CancellationToken ct)
    {
        using var link = PadLink.Open(trace);
        await link.QueryAsync(PadCommand.CONNECT, [], ct);
        try
        {
            var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
            for (byte layer = 0; layer < info.LayerCount; layer++)
            {
                await output.WriteLineAsync($"layer {layer} '{await KeyReader.LayerNameAsync(link, layer, ct)}'");
                for (byte key = 0; key < info.KeyCount; key++)
                {
                    var slot = await KeyReader.ReadAsync(link, layer, key, ct);
                    await output.WriteLineAsync(
                        $"  key {slot.Key} type {slot.Type} sub {slot.SubType} trigger {slot.Trigger} " +
                        $"name '{slot.Name}' values {Convert.ToHexStringLower(slot.Values)}");
                }
            }
        }
        finally
        {
            await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
        }

        return ExitCode.Success;
    }
}
