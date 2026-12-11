using Padctl.Shared;

namespace Padctl.Protocol;

sealed record ProductInfo(
    byte Type,
    byte KeyCount,
    string Firmware,
    string Bootloader,
    byte ActiveLayer,
    byte LayerCount,
    byte MaxLayers)
{
    const int PAYLOAD_LENGTH = 12;

    // payload: status, type, key count, firmware x3, bootloader x3, active layer, layer count, max layers
    public static ProductInfo Parse(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < PAYLOAD_LENGTH)
        {
            throw PadctlException.Device($"product info is {payload.Length} bytes, expected {PAYLOAD_LENGTH}");
        }

        return new ProductInfo(
            payload[1],
            payload[2],
            Version(payload.Slice(3, 3)),
            Version(payload.Slice(6, 3)),
            payload[9],
            payload[10],
            payload[11]);
    }

    static string Version(ReadOnlySpan<byte> parts) => $"{parts[0]}.{parts[1]}.{parts[2]}";
}
