using Padctl.Protocol;

namespace Padctl.Tests;

public class FrameTests
{
    const int COMMAND_REPORT_LENGTH = 65;

    [Test]
    public async Task Writes_an_empty_command_with_its_checksum()
    {
        var report = new byte[COMMAND_REPORT_LENGTH];
        Frame.Write(report, PadCommand.PRODUCT_INFO, []);

        await Assert.That(Convert.ToHexString(report.AsSpan(0, 4))).IsEqualTo("00600060");
    }

    [Test]
    public async Task Writes_a_read_key_request()
    {
        var report = new byte[COMMAND_REPORT_LENGTH];
        Frame.Write(report, PadCommand.READ_KEY, [0xff, 0x00, 0x01]);

        await Assert.That(Convert.ToHexString(report.AsSpan(0, 7))).IsEqualTo("006203FF00019F");
    }

    [Test]
    public async Task Clears_whatever_was_in_the_report()
    {
        var report = new byte[COMMAND_REPORT_LENGTH];
        Array.Fill(report, (byte)0xaa);
        Frame.Write(report, PadCommand.CONNECT, []);

        await Assert.That(report.AsSpan(4).IndexOfAnyExcept((byte)0)).IsEqualTo(-1);
    }

    [Test]
    public async Task Reads_back_what_it_wrote()
    {
        var report = new byte[COMMAND_REPORT_LENGTH];
        Frame.Write(report, PadCommand.READ_KEY, [0xff, 0x02, 0x08]);

        var ok = Frame.TryRead(report, out var command, out var data);
        var hex = Convert.ToHexString(data);

        await Assert.That(ok).IsTrue();
        await Assert.That(command).IsEqualTo(PadCommand.READ_KEY);
        await Assert.That(hex).IsEqualTo("FF0208");
    }

    [Test]
    public async Task Rejects_a_bad_checksum()
    {
        var report = new byte[COMMAND_REPORT_LENGTH];
        Frame.Write(report, PadCommand.PRODUCT_INFO, [0x01]);
        report[3] ^= 0x40;

        await Assert.That(Frame.TryRead(report, out _, out _)).IsFalse();
    }

    [Test]
    public async Task Rejects_a_length_past_the_report()
    {
        byte[] report = [0x00, 0xfb, 0xf0, 0x00, 0x00];

        await Assert.That(Frame.TryRead(report, out _, out _)).IsFalse();
    }

    [Test]
    public async Task Rejects_a_data_block_that_does_not_fit()
    {
        var report = new byte[8];

        await Assert.That(() => Frame.Write(report, PadCommand.READ_KEY, new byte[5])).Throws<ArgumentException>();
    }
}
