using System.Text;
using Padctl.Protocol;

namespace Padctl.Device;

// stores one whole layer the way the vendor app does: begin, every key, end
static class LayerWriter
{
    static readonly TimeSpan KeyGap = TimeSpan.FromMilliseconds(10);

    public static async Task WriteAsync(PadLink link, byte layer, byte lastLayer, string name, IReadOnlyList<KeySlot> keys, CancellationToken ct)
    {
        await link.QueryAsync(PadCommand.LAYER_BEGIN, [layer, lastLayer, .. Encoding.BigEndianUnicode.GetBytes(name)], ct);
        foreach (var slot in keys)
        {
            await Task.Delay(KeyGap, ct);
            foreach (var packet in KeyPackets.For(slot))
            {
                await link.QueryAsync(PadCommand.SET_KEY, packet, ct);
            }
        }

        await link.QueryAsync(PadCommand.LAYER_END, [layer, lastLayer], ct);
    }
}
