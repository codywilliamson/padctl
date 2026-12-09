using Padctl.Layouts;
using Padctl.Protocol;

namespace Padctl.Device;

sealed record PadLayer(string Name, List<KeySlot> Keys);

static class PadReader
{
    public static async Task<List<PadLayer>> ReadAllAsync(PadLink link, ProductInfo info, CancellationToken ct)
    {
        var layers = new List<PadLayer>();
        for (byte layer = 0; layer < info.LayerCount; layer++)
        {
            var name = await KeyReader.LayerNameAsync(link, layer, ct);
            var keys = new List<KeySlot>();
            for (byte key = 0; key < info.KeyCount; key++)
            {
                keys.Add(await KeyReader.ReadAsync(link, layer, key, ct));
            }

            layers.Add(new PadLayer(name, keys));
        }

        return layers;
    }

    public static Layout ToLayout(List<PadLayer> layers) =>
        new([.. layers.Select(layer => new LayoutLayer(layer.Name, [.. layer.Keys.Select(LayoutCodec.ToEntry)]))]);
}
