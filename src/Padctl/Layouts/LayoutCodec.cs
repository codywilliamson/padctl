using System.Text;
using Padctl.Shared;
using Padctl.Protocol;

namespace Padctl.Layouts;

// layout file entries to and from what the pad stores
static class LayoutCodec
{
    public const int MAX_NAME_LENGTH = 16;
    const byte SINGLE_KEY = 0;
    const byte MULTI_KEY = 1;
    const byte TEXT_KEY = 2;
    const byte UNICODE_TEXT = 0;
    const byte NO_SUB_TYPE = 0xff;
    const byte ON_PRESS = 0;
    const byte NO_KEY = 0;

    public static KeySlot ToSlot(byte layer, byte key, LayoutKey entry)
    {
        var where = $"layer {layer} key {key}";
        var kinds = (entry.Chord is null ? 0 : 1) + (entry.Text is null ? 0 : 1) + (entry.Macro is null ? 0 : 1) + (entry.Raw is null ? 0 : 1);
        if (kinds > 1)
        {
            throw Invalid($"{where} sets more than one of chord, text, macro and raw");
        }

        var name = entry.Name ?? "";
        if (name.Length > MAX_NAME_LENGTH)
        {
            throw Invalid($"{where} name '{name}' is longer than {MAX_NAME_LENGTH} characters");
        }

        if (entry.Raw is { } raw)
        {
            return new KeySlot(layer, key, raw.Type, raw.SubType, raw.Trigger, name, ParseHex(where, raw.Values));
        }

        if (entry.Text is { } text)
        {
            return new KeySlot(layer, key, TEXT_KEY, UNICODE_TEXT, ON_PRESS, name, Encoding.BigEndianUnicode.GetBytes(text));
        }

        if (entry.Macro is { } macro)
        {
            if (!MacroCodec.TryMode(macro.Mode, out var mode))
            {
                throw Invalid($"{where} macro mode '{macro.Mode}' is unknown", "fix: use once, repeat or toggle");
            }

            return new KeySlot(layer, key, MacroCodec.MACRO_KEY, mode, ON_PRESS, name, MacroCodec.Encode(where, macro));
        }

        if (entry.Chord is { } chord)
        {
            if (chord.Count == 0)
            {
                throw Invalid($"{where} has an empty chord");
            }

            var codes = new byte[chord.Count];
            for (var i = 0; i < chord.Count; i++)
            {
                if (!KeyNames.TryCode(chord[i], out codes[i]))
                {
                    throw Invalid($"{where} has unknown key '{chord[i]}'", "fix: names look like ctrl, shift, alt, win, a, 7, f5, enter");
                }
            }

            return new KeySlot(layer, key, codes.Length == 1 ? SINGLE_KEY : MULTI_KEY, NO_SUB_TYPE, ON_PRESS, name, codes);
        }

        return new KeySlot(layer, key, SINGLE_KEY, NO_SUB_TYPE, ON_PRESS, name, [NO_KEY]);
    }

    public static LayoutKey ToEntry(KeySlot slot)
    {
        var name = slot.Name.Length == 0 ? null : slot.Name;
        if (slot is { Type: SINGLE_KEY, Trigger: ON_PRESS, Values: [NO_KEY] })
        {
            return new LayoutKey(name);
        }

        if (slot.Type is SINGLE_KEY or MULTI_KEY && slot.Trigger == ON_PRESS && ChordNames(slot.Values) is { } chord)
        {
            return new LayoutKey(name, Chord: chord);
        }

        if (slot is { Type: TEXT_KEY, SubType: UNICODE_TEXT, Trigger: ON_PRESS })
        {
            return new LayoutKey(name, Text: PadText.Decode(slot.Values));
        }

        if (MacroCodec.TryDecode(slot) is { } decoded)
        {
            return new LayoutKey(name, Macro: decoded);
        }

        return new LayoutKey(name, Raw: new RawKey(slot.Type, slot.SubType, slot.Trigger, Convert.ToHexStringLower(slot.Values)));
    }

    public static string Describe(KeySlot slot)
    {
        var entry = ToEntry(slot);
        var label = entry.Name is null ? "" : $" '{entry.Name}'";
        return entry switch
        {
            { Chord: { } chord } => $"chord {string.Join('+', chord)}{label}",
            { Text: { } text } => $"text \"{text}\"{label}",
            { Macro: { } steps } => $"macro {steps.Mode} ({steps.Steps.Count} steps){label}",
            { Raw: { } raw } => $"raw type {raw.Type} ({raw.Values.Length / 2} bytes){label}",
            _ => $"unassigned{label}",
        };
    }

    static List<string>? ChordNames(byte[] codes)
    {
        var names = new List<string>(codes.Length);
        foreach (var code in codes)
        {
            if (!KeyNames.TryName(code, out var name))
            {
                return null;
            }

            names.Add(name);
        }

        return names.Count == 0 ? null : names;
    }

    static byte[] ParseHex(string where, string hex)
    {
        try
        {
            return Convert.FromHexString(hex);
        }
        catch (FormatException)
        {
            throw Invalid($"{where} raw values '{hex}' are not hex");
        }
    }

    static PadctlException Invalid(string message, string? hint = null) => PadctlException.Usage(message, hint);
}
