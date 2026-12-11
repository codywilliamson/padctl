using System.Buffers.Binary;
using Padctl.Shared;
using Padctl.Protocol;

namespace Padctl.Layouts;

// a macro is a run of four-byte records: key code, 0 for down or 1 for up, then the wait after it in ms, low byte first
static class MacroCodec
{
    public const byte MACRO_KEY = 5;
    public const int DEFAULT_WAIT_MS = 50;
    public const int MIN_WAIT_MS = 5;
    public const int MAX_WAIT_MS = 60000;
    const int RECORD_LENGTH = 4;
    const byte KEY_DOWN = 0;
    const byte KEY_UP = 1;
    const string HINT = "fix: steps look like \"down ctrl\", \"tap c\", \"up ctrl\" or \"tap enter 200\"";

    // index is the sub type the pad stores
    static readonly string[] Modes = ["once", "repeat", "toggle"];

    public static bool TryMode(string? mode, out byte subType)
    {
        var index = Array.IndexOf(Modes, mode ?? Modes[0]);
        subType = (byte)Math.Max(index, 0);
        return index >= 0;
    }

    public static byte[] Encode(string where, MacroKey macro)
    {
        if (macro.Steps is not { Count: > 0 })
        {
            throw Invalid($"{where} macro has no steps");
        }

        var values = new List<byte>();
        foreach (var step in macro.Steps)
        {
            var parts = step.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var wait = DEFAULT_WAIT_MS;
            if (parts.Length is < 2 or > 3
                || !KeyNames.TryCode(parts[1], out var code)
                || (parts.Length == 3 && !int.TryParse(parts[2], out wait)))
            {
                throw Invalid($"{where} macro step '{step}' is not understood");
            }

            if (wait is < MIN_WAIT_MS or > MAX_WAIT_MS)
            {
                throw Invalid($"{where} macro step '{step}' waits {wait} ms, the pad takes {MIN_WAIT_MS} to {MAX_WAIT_MS}");
            }

            switch (parts[0])
            {
                case "down":
                    Add(values, code, KEY_DOWN, wait);
                    break;
                case "up":
                    Add(values, code, KEY_UP, wait);
                    break;
                case "tap":
                    Add(values, code, KEY_DOWN, wait);
                    Add(values, code, KEY_UP, wait);
                    break;
                default:
                    throw Invalid($"{where} macro step '{step}' is not understood");
            }
        }

        return [.. values];
    }

    // null when the pad holds a macro this format can't express, so the caller keeps it raw
    public static MacroKey? TryDecode(KeySlot slot)
    {
        if (slot.Type != MACRO_KEY || slot.Trigger != 0 || slot.SubType >= Modes.Length
            || slot.Values.Length == 0 || slot.Values.Length % RECORD_LENGTH != 0)
        {
            return null;
        }

        var steps = new List<string>();
        for (var offset = 0; offset < slot.Values.Length; offset += RECORD_LENGTH)
        {
            var record = slot.Values.AsSpan(offset, RECORD_LENGTH);
            int wait = BinaryPrimitives.ReadUInt16LittleEndian(record[2..]);
            if (!KeyNames.TryName(record[0], out var name) || record[1] > KEY_UP || wait is < MIN_WAIT_MS or > MAX_WAIT_MS)
            {
                return null;
            }

            var verb = record[1] == KEY_DOWN ? "down" : "up";
            steps.Add(wait == DEFAULT_WAIT_MS ? $"{verb} {name}" : $"{verb} {name} {wait}");
        }

        return new MacroKey(Modes[slot.SubType], steps);
    }

    static void Add(List<byte> values, byte code, byte action, int wait)
    {
        values.Add(code);
        values.Add(action);
        values.Add((byte)wait);
        values.Add((byte)(wait >> 8));
    }

    static PadctlException Invalid(string message) => PadctlException.Usage(message, HINT);
}
