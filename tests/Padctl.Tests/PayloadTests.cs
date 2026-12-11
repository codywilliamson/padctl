using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Tests;

// payloads captured from a real 9-key pad on firmware 1.1.1
public class PayloadTests
{
    [Test]
    public async Task Parses_the_captured_product_info()
    {
        var info = ProductInfo.Parse(Convert.FromHexString("000109010101000201000106"));

        await Assert.That(info).IsEqualTo(new ProductInfo(1, 9, "1.1.1", "0.2.1", 0, 1, 6));
    }

    [Test]
    public async Task Rejects_a_short_product_info() =>
        await Assert.That(() => ProductInfo.Parse(new byte[4])).Throws<PadctlException>();

    [Test]
    public async Task Decodes_a_captured_key_name()
    {
        var name = PadText.Decode(Convert.FromHexString("00530070006F0074006900660079"));

        await Assert.That(name).IsEqualTo("Spotify");
    }

    [Test]
    public async Task Parses_a_key_event_report()
    {
        byte[] report = [0x00, 0xfb, 0x03, 0x02, 0x05, 0x01, 0x00, 0x00];
        report[6] = Frame.Checksum(report.AsSpan(1, 5));

        var ok = PadEvent.TryParse(report, out var padEvent);

        await Assert.That(ok).IsTrue();
        await Assert.That(padEvent).IsEqualTo(new PadEvent(2, 5, 1));
    }

    [Test]
    public async Task Ignores_a_report_that_is_not_a_key_event()
    {
        var report = new byte[17];
        Frame.Write(report, PadCommand.PRODUCT_INFO, [0x00, 0x01, 0x02]);

        await Assert.That(PadEvent.TryParse(report, out _)).IsFalse();
    }
}
