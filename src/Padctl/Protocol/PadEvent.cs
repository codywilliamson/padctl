namespace Padctl.Protocol;

readonly record struct PadEvent(byte Layer, byte Key, byte Kind)
{
    const int PAYLOAD_LENGTH = 3;

    public static bool TryParse(ReadOnlySpan<byte> report, out PadEvent padEvent)
    {
        padEvent = default;
        if (!Frame.TryRead(report, out var command, out var data) || command != PadCommand.KEY_EVENT || data.Length < PAYLOAD_LENGTH)
        {
            return false;
        }

        padEvent = new PadEvent(data[0], data[1], data[2]);
        return true;
    }
}
