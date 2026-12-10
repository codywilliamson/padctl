using Padctl.Layouts;

namespace Padctl.Features.Show;

// what one key does, in words short enough to sit on a keycap
sealed record KeyCard(int Number, string Title, string Detail)
{
    const byte LAUNCHER_KEY = 3;

    public static KeyCard For(int number, LayoutKey key) => new(number, key.Name ?? "", key switch
    {
        { Chord: { } chord } => string.Join('+', chord),
        { Text: { } text } => $"types \"{text}\"",
        { Macro: { } macro } => $"macro, {macro.Mode ?? "once"}, {macro.Steps.Count} steps",
        { Raw.Type: LAUNCHER_KEY } => "launcher (Vaydeer app)",
        { Raw: { } raw } => $"raw type {raw.Type}",
        _ => "unassigned",
    });

    // the pad is square, keys run left to right from the top left
    public static int Columns(int keyCount) => Math.Max(1, (int)Math.Ceiling(Math.Sqrt(keyCount)));
}
