using System.Text;

namespace Padctl.Protocol;

// the data blocks of the set-key (0x61) commands that store one key, in send order
static class KeyPackets
{
    public const byte HEAD_PACKET = 0xff;
    public const byte END_PACKET = 0xfe;
    public const int PACKET_NUMBERS = 16;
    public const int VALUES_PER_PACKET = 60;

    public static List<byte[]> For(KeySlot slot)
    {
        var packets = new List<byte[]>
        {
            (byte[])[HEAD_PACKET, slot.Layer, slot.Key, slot.Type, slot.SubType, slot.Trigger, .. Encoding.BigEndianUnicode.GetBytes(slot.Name)],
        };
        for (var offset = 0; offset < slot.Values.Length; offset += VALUES_PER_PACKET)
        {
            var number = (byte)(offset / VALUES_PER_PACKET % PACKET_NUMBERS);
            var count = Math.Min(VALUES_PER_PACKET, slot.Values.Length - offset);
            packets.Add([number, .. slot.Values.AsSpan(offset, count)]);
        }

        packets.Add([END_PACKET]);
        return packets;
    }
}
