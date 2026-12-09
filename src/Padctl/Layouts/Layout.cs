using System.Text.Json;
using System.Text.Json.Serialization;

namespace Padctl.Layouts;

sealed record Layout(List<LayoutLayer> Layers);

sealed record LayoutLayer(string Name, List<LayoutKey> Keys);

// at most one of chord, text or raw. none of them is an unassigned key
sealed record LayoutKey(string? Name = null, List<string>? Chord = null, string? Text = null, RawKey? Raw = null);

// a key kind padctl doesn't model yet, kept byte for byte
sealed record RawKey(byte Type, byte SubType, byte Trigger, string Values);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    WriteIndented = true)]
[JsonSerializable(typeof(Layout))]
sealed partial class LayoutJson : JsonSerializerContext;
