namespace Padctl.Protocol;

// wire format after the hid report id byte: command, length, data, xor checksum
static class Frame
{
    const int REPORT_ID_LENGTH = 1;
    const int HEADER_LENGTH = 2;
    const int CHECKSUM_LENGTH = 1;
    const int OVERHEAD = REPORT_ID_LENGTH + HEADER_LENGTH + CHECKSUM_LENGTH;

    public static void Write(Span<byte> report, byte command, ReadOnlySpan<byte> data)
    {
        if (data.Length > report.Length - OVERHEAD)
        {
            throw new ArgumentException($"{data.Length} data bytes don't fit a {report.Length} byte report", nameof(data));
        }

        report.Clear();
        report[REPORT_ID_LENGTH] = command;
        report[REPORT_ID_LENGTH + 1] = (byte)data.Length;
        data.CopyTo(report[(REPORT_ID_LENGTH + HEADER_LENGTH)..]);
        var framed = report.Slice(REPORT_ID_LENGTH, HEADER_LENGTH + data.Length);
        report[REPORT_ID_LENGTH + framed.Length] = Checksum(framed);
    }

    public static bool TryRead(ReadOnlySpan<byte> report, out byte command, out ReadOnlySpan<byte> data)
    {
        command = 0;
        data = default;
        if (report.Length < OVERHEAD)
        {
            return false;
        }

        int length = report[REPORT_ID_LENGTH + 1];
        if (length > report.Length - OVERHEAD)
        {
            return false;
        }

        var framed = report.Slice(REPORT_ID_LENGTH, HEADER_LENGTH + length);
        if (report[REPORT_ID_LENGTH + framed.Length] != Checksum(framed))
        {
            return false;
        }

        command = framed[0];
        data = framed[HEADER_LENGTH..];
        return true;
    }

    public static byte Checksum(ReadOnlySpan<byte> bytes)
    {
        byte checksum = 0;
        foreach (var value in bytes)
        {
            checksum ^= value;
        }

        return checksum;
    }
}
