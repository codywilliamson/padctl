using Padctl.Layouts;
using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Tests;

public class MacroTests
{
    static KeySlot Slot(string? mode, params string[] steps) =>
        LayoutCodec.ToSlot(0, 5, new LayoutKey("m", Macro: new MacroKey(mode, [.. steps])));

    [Test]
    public async Task A_step_is_key_action_and_a_little_endian_wait()
    {
        var slot = Slot("once", "down ctrl", "up ctrl 300");

        await Assert.That(slot.Type).IsEqualTo((byte)5);
        await Assert.That(slot.SubType).IsEqualTo((byte)0);
        await Assert.That(Convert.ToHexStringLower(slot.Values)).IsEqualTo("11003200" + "11012c01");
    }

    [Test]
    public async Task A_tap_is_a_down_and_an_up()
    {
        var slot = Slot(null, "tap c");

        await Assert.That(Convert.ToHexStringLower(slot.Values)).IsEqualTo("43003200" + "43013200");
    }

    [Test]
    public async Task Modes_map_to_the_sub_type_the_pad_stores()
    {
        await Assert.That(Slot("repeat", "tap a").SubType).IsEqualTo((byte)1);
        await Assert.That(Slot("toggle", "tap a").SubType).IsEqualTo((byte)2);
    }

    [Test]
    public async Task A_macro_survives_a_round_trip()
    {
        var slot = Slot("toggle", "down shift", "tap h 20", "up shift", "tap i 60000");

        var entry = LayoutCodec.ToEntry(slot);
        var back = LayoutCodec.ToSlot(0, 5, entry);

        await Assert.That(entry.Macro!.Steps).IsEquivalentTo(
            ["down shift", "down h 20", "up h 20", "up shift", "down i 60000", "up i 60000"]);
        await Assert.That(back.SameAs(slot)).IsTrue();
    }

    [Test]
    public async Task A_macro_the_format_cannot_express_stays_raw()
    {
        // sub type 3 is the vendor's unfinished sequence mode
        var entry = LayoutCodec.ToEntry(new KeySlot(0, 5, 5, 3, 0, "", Convert.FromHexString("41003200")));

        await Assert.That(entry.Macro).IsNull();
        await Assert.That(entry.Raw!.Values).IsEqualTo("41003200");
    }

    [Test]
    [Arguments("hold ctrl")]
    [Arguments("down")]
    [Arguments("down hyper")]
    [Arguments("tap a soon")]
    [Arguments("tap a 4")]
    [Arguments("tap a 60001")]
    public async Task A_bad_step_is_quoted_in_the_error(string step) =>
        await Assert.That(() => Slot("once", step)).Throws<PadctlException>().WithMessageContaining($"'{step}'");

    [Test]
    public async Task An_unknown_mode_is_refused() =>
        await Assert.That(() => Slot("forever", "tap a")).Throws<PadctlException>().WithMessageContaining("'forever'");

    [Test]
    public async Task A_macro_with_no_steps_is_refused() =>
        await Assert.That(() => Slot("once")).Throws<PadctlException>();
}
