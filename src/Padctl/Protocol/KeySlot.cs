using System.Text;

namespace Padctl.Protocol;

sealed record KeySlot(byte Layer, byte Key, byte Type, byte SubType, byte Trigger, string Name, byte[] Values)
{
    const int NAME_OFFSET = 5;

    // head payload: status, unknown, type, sub type, trigger, then the name as utf-16 big endian
    public static KeySlot Parse(byte layer, byte key, ReadOnlySpan<byte> head, byte[] values) =>
        new(layer, key, head[2], head[3], head[4], PadText.Decode(head[NAME_OFFSET..]), values);

    // record equality compares the values array by reference
    public bool SameAs(KeySlot other) =>
        (Layer, Key, Type, SubType, Trigger, Name) == (other.Layer, other.Key, other.Type, other.SubType, other.Trigger, other.Name)
        && Values.AsSpan().SequenceEqual(other.Values);
}

static class PadText
{
    public static string Decode(ReadOnlySpan<byte> bytes) =>
        Encoding.BigEndianUnicode.GetString(bytes[..(bytes.Length & ~1)]).TrimEnd('\0');
}
