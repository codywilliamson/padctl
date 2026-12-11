using Padctl.Layouts;
using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Tests;

public class LayoutTests
{
    [Test]
    public async Task A_chord_becomes_a_multi_key_of_virtual_key_codes()
    {
        var slot = LayoutCodec.ToSlot(0, 0, new LayoutKey("Mute", Chord: ["win", "alt", "k"]));

        await Assert.That(slot.Type).IsEqualTo((byte)1);
        await Assert.That(slot.SubType).IsEqualTo((byte)0xff);
        await Assert.That(Convert.ToHexStringLower(slot.Values)).IsEqualTo("5b124b");
    }

    [Test]
    public async Task A_one_key_chord_matches_the_single_key_the_pad_already_holds()
    {
        // key 7 of the stock config: type 0, value 0x30, named '0'
        var slot = LayoutCodec.ToSlot(0, 7, new LayoutKey("0", Chord: ["0"]));

        await Assert.That(slot.SameAs(new KeySlot(0, 7, 0, 0xff, 0, "0", [0x30]))).IsTrue();
    }

    [Test]
    public async Task An_empty_entry_is_the_unassigned_key_the_pad_reports()
    {
        var slot = LayoutCodec.ToSlot(0, 3, new LayoutKey());

        await Assert.That(slot.SameAs(new KeySlot(0, 3, 0, 0xff, 0, "", [0x00]))).IsTrue();
    }

    [Test]
    public async Task Every_key_kind_survives_a_round_trip()
    {
        KeySlot[] slots =
        [
            new(0, 0, 0, 0xff, 0, "", [0x00]),
            new(0, 1, 1, 0xff, 0, "Mute", [0x5b, 0x12, 0x4b]),
            new(0, 2, 2, 0, 0, "Sig", Convert.FromHexString("00680069")),
            new(0, 3, 3, 0xff, 0, "Spotify", Convert.FromHexString("030043003a")),
            new(0, 4, 0, 0xff, 0, "odd", [0x07]),
        ];

        foreach (var slot in slots)
        {
            var back = LayoutCodec.ToSlot(slot.Layer, slot.Key, LayoutCodec.ToEntry(slot));
            await Assert.That(back.SameAs(slot)).IsTrue().Because(LayoutCodec.Describe(slot));
        }
    }

    [Test]
    public async Task An_unknown_key_name_is_named_in_the_error() =>
        await Assert.That(() => LayoutCodec.ToSlot(0, 2, new LayoutKey(Chord: ["ctrl", "hyper"])))
            .Throws<PadctlException>().WithMessageContaining("'hyper'");

    [Test]
    public async Task Two_kinds_on_one_key_are_refused() =>
        await Assert.That(() => LayoutCodec.ToSlot(0, 2, new LayoutKey(Chord: ["a"], Text: "a"))).Throws<PadctlException>();

    [Test]
    public async Task A_long_name_is_refused() =>
        await Assert.That(() => LayoutCodec.ToSlot(0, 2, new LayoutKey(new string('x', 17)))).Throws<PadctlException>();

    [Test]
    public async Task A_short_key_is_a_head_one_value_packet_and_an_end()
    {
        var packets = KeyPackets.For(new KeySlot(0, 0, 1, 0xff, 0, "Mute", [0x5b, 0x12, 0x4b]));

        await Assert.That(packets.Select(Convert.ToHexStringLower)).IsEquivalentTo(
            ["ff000001ff00004d007500740065", "005b124b", "fe"]);
    }

    [Test]
    public async Task Long_values_split_into_numbered_sixty_byte_packets()
    {
        var packets = KeyPackets.For(new KeySlot(1, 4, 3, 0xff, 0, "", new byte[130]));

        await Assert.That(packets.Select(packet => packet.Length)).IsEquivalentTo([6, 61, 61, 11, 1]);
        await Assert.That(packets.Skip(1).Take(3).Select(packet => packet[0])).IsEquivalentTo(new byte[] { 0, 1, 2 });
    }

    [Test]
    public async Task Packet_numbers_wrap_after_fifteen()
    {
        var packets = KeyPackets.For(new KeySlot(0, 0, 3, 0xff, 0, "", new byte[60 * 17]));

        await Assert.That(packets[16][0]).IsEqualTo((byte)15);
        await Assert.That(packets[17][0]).IsEqualTo((byte)0);
    }
}
