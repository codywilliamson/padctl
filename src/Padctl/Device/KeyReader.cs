using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Device;

static class KeyReader
{
    const byte HEAD_PACKET = 0xff;
    const byte END_PACKET = 0xfe;
    const int PACKET_NUMBERS = 16;
    const int MAX_PACKETS = 64;
    const int VALUES_OFFSET = 2;

    public static async Task<string> LayerNameAsync(PadLink link, byte layer, CancellationToken ct)
    {
        var payload = await link.QueryAsync(PadCommand.LAYER_NAME, [layer], ct);
        return PadText.Decode(payload.AsSpan(1));
    }

    // a head packet with type and name, then value packets numbered 0-15 round robin until the end marker
    public static async Task<KeySlot> ReadAsync(PadLink link, byte layer, byte key, CancellationToken ct)
    {
        var head = await link.QueryAsync(PadCommand.READ_KEY, [HEAD_PACKET, layer, key], ct);
        var values = new List<byte>();
        for (var packet = 0; packet < MAX_PACKETS; packet++)
        {
            var part = await link.QueryAsync(PadCommand.READ_KEY, [(byte)(packet % PACKET_NUMBERS), layer, key], ct);
            if (part.Length < VALUES_OFFSET || part[1] == END_PACKET)
            {
                return KeySlot.Parse(layer, key, head, [.. values]);
            }

            values.AddRange(part.AsSpan(VALUES_OFFSET));
        }

        throw PadctlException.Device($"key {key} on layer {layer} never sent its end packet");
    }
}
