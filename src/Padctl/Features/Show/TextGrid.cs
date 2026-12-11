using Padctl.Layouts;

namespace Padctl.Features.Show;

// the pad as a grid of boxes, one line of text per list entry
static class TextGrid
{
    const int CELL_WIDTH = 22;
    const string ELLIPSIS = "…";

    public static List<string> Lines(Layout layout)
    {
        var lines = new List<string>();
        for (var layer = 0; layer < layout.Layers.Count; layer++)
        {
            lines.Add($"layer {layer} '{layout.Layers[layer].Name}'");
            AddLayer(lines, layout.Layers[layer].Keys);
        }

        return lines;
    }

    static void AddLayer(List<string> lines, List<LayoutKey> keys)
    {
        var columns = KeyCard.Columns(keys.Count);
        var cards = keys.Select((key, number) => KeyCard.For(number, key)).ToList();
        lines.Add(Rule('┌', '┬', '┐', columns));
        for (var start = 0; start < cards.Count; start += columns)
        {
            if (start > 0)
            {
                lines.Add(Rule('├', '┼', '┤', columns));
            }

            var row = Enumerable.Range(start, columns).Select(i => i < cards.Count ? cards[i] : null).ToList();
            lines.Add(Line(row, card => card.Number.ToString()));
            lines.Add(Line(row, card => card.Title));
            lines.Add(Line(row, card => card.Detail));
        }

        lines.Add(Rule('└', '┴', '┘', columns));
    }

    static string Rule(char left, char middle, char right, int columns) =>
        left + string.Join(middle, Enumerable.Repeat(new string('─', CELL_WIDTH + 2), columns)) + right;

    static string Line(List<KeyCard?> row, Func<KeyCard, string> part) =>
        "│" + string.Join("│", row.Select(card => $" {Fit(card is null ? "" : part(card))} ")) + "│";

    // typed text can hold a newline or tab, which would break the box
    static string Fit(string value)
    {
        var flat = value.Replace('\n', ' ').Replace('\t', ' ');
        return flat.Length <= CELL_WIDTH ? flat.PadRight(CELL_WIDTH) : flat[..(CELL_WIDTH - 1)] + ELLIPSIS;
    }
}