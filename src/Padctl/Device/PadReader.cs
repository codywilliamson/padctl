using Padctl.Layouts;
using Padctl.Protocol;

namespace Padctl.Device;

sealed record PadLayer(string Name, List<KeySlot> Keys);

sealed record PadSnapshot(ProductInfo Info, Layout Layout);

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

    // opens the pad, reads every layer and lets go of it again
    public static async Task<PadSnapshot> ReadSnapshotAsync(CancellationToken ct)
    {
        using var link = PadLink.Open();
        await link.QueryAsync(PadCommand.CONNECT, [], ct);
        try
        {
            var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
            return new PadSnapshot(info, ToLayout(await ReadAllAsync(link, info, ct)));
        }
        finally
        {
            await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
        }
    }

    public static Layout ToLayout(List<PadLayer> layers) =>
        new([.. layers.Select(layer => new LayoutLayer(layer.Name, [.. layer.Keys.Select(LayoutCodec.ToEntry)]))]);
}
