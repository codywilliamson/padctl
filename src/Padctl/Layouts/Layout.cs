using System.Text.Json;
using System.Text.Json.Serialization;

namespace Padctl.Layouts;

sealed record Layout(List<LayoutLayer> Layers);

sealed record LayoutLayer(string Name, List<LayoutKey> Keys);

// at most one of chord, text, macro or raw. none of them is an unassigned key
sealed record LayoutKey(string? Name = null, List<string>? Chord = null, string? Text = null, MacroKey? Macro = null, RawKey? Raw = null);

// mode is once, repeat (while held) or toggle. steps are "down ctrl", "up ctrl" or "tap c", with an optional wait in ms
sealed record MacroKey(string? Mode, List<string> Steps);

// a key kind padctl doesn't model yet, kept byte for byte
sealed record RawKey(byte Type, byte SubType, byte Trigger, string Values);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    WriteIndented = true)]
[JsonSerializable(typeof(Layout))]
sealed partial class LayoutJson : JsonSerializerContext
{
    // the same file on one line, for --json. a context built from options ignores the attribute above
    public static LayoutJson Compact { get; } = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
