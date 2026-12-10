using Padctl.Features.Show;
using Padctl.Layouts;

namespace Padctl.Tests;

public class ShowTests
{
    static readonly Layout Pad = new([new LayoutLayer("Layer1",
    [
        new LayoutKey("Mute", Chord: ["win", "alt", "k"]),
        new LayoutKey("Sig", Text: "<b>hi</b>"),
        new LayoutKey("Hi", Macro: new MacroKey("once", ["tap h", "tap i"])),
        new LayoutKey("Spotify", Raw: new RawKey(3, 3, 0, "00")),
        new LayoutKey("A name that runs far too long to fit", Chord: ["a"]),
        new LayoutKey(),
        new LayoutKey(),
        new LayoutKey(),
        new LayoutKey(),
    ])]);

    [Test]
    public async Task Each_kind_of_key_says_what_it_does()
    {
        var details = Pad.Layers[0].Keys.Select((key, number) => KeyCard.For(number, key).Detail).ToList();

        await Assert.That(details[0]).IsEqualTo("win+alt+k");
        await Assert.That(details[1]).IsEqualTo("types \"<b>hi</b>\"");
        await Assert.That(details[2]).IsEqualTo("macro, once, 2 steps");
        await Assert.That(details[3]).IsEqualTo("launcher (Vaydeer app)");
        await Assert.That(details[5]).IsEqualTo("unassigned");
    }

    [Test]
    public async Task Nine_keys_draw_as_three_rows_of_equal_width()
    {
        var lines = TextGrid.Render(Pad).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToList();

        // layer heading, top rule, then 3 rows of 3 lines with a rule after each
        await Assert.That(lines.Count).IsEqualTo(14);
        await Assert.That(lines.Skip(1).Select(line => line.Length).Distinct().Count()).IsEqualTo(1);
        await Assert.That(lines[3]).Contains("Mute");
        await Assert.That(lines[4]).Contains("win+alt+k");
        await Assert.That(lines[7]).Contains("…");
    }

    [Test]
    public async Task The_page_escapes_what_the_keys_hold()
    {
        var html = HtmlCard.Render(Pad);

        await Assert.That(html).Contains("&lt;b&gt;hi&lt;/b&gt;");
        await Assert.That(html).DoesNotContain("<b>hi</b>");
        await Assert.That(html).Contains("repeat(3, 1fr)");
    }

    [Test]
    [Arguments(9, 3)]
    [Arguments(4, 2)]
    [Arguments(6, 3)]
    public async Task Columns_follow_the_key_count(int keys, int columns)
    {
        await Assert.That(KeyCard.Columns(keys)).IsEqualTo(columns);
    }
}
