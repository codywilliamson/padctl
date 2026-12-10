using System.Text;
using Padctl.Layouts;

namespace Padctl.Features.Show;

static class TextGrid
{
    const int CELL_WIDTH = 22;
    const string ELLIPSIS = "…";

    public static string Render(Layout layout)
    {
        var text = new StringBuilder();
        for (var layer = 0; layer < layout.Layers.Count; layer++)
        {
            text.AppendLine($"layer {layer} '{layout.Layers[layer].Name}'");
            AppendLayer(text, layout.Layers[layer].Keys);
        }

        return text.ToString();
    }

    static void AppendLayer(StringBuilder text, List<LayoutKey> keys)
    {
        var columns = KeyCard.Columns(keys.Count);
        var cards = keys.Select((key, number) => KeyCard.For(number, key)).ToList();
        text.AppendLine(Rule('┌', '┬', '┐', columns));
        for (var start = 0; start < cards.Count; start += columns)
        {
            if (start > 0)
            {
                text.AppendLine(Rule('├', '┼', '┤', columns));
            }

            var row = Enumerable.Range(start, columns).Select(i => i < cards.Count ? cards[i] : null).ToList();
            text.AppendLine(Line(row, card => card.Number.ToString()));
            text.AppendLine(Line(row, card => card.Title));
            text.AppendLine(Line(row, card => card.Detail));
        }

        text.AppendLine(Rule('└', '┴', '┘', columns));
    }

    static string Rule(char left, char middle, char right, int columns) =>
        left + string.Join(middle, Enumerable.Repeat(new string('─', CELL_WIDTH + 2), columns)) + right;

    static string Line(List<KeyCard?> row, Func<KeyCard, string> part) =>
        "│" + string.Join("│", row.Select(card => $" {Fit(card is null ? "" : part(card))} ")) + "│";

    static string Fit(string value) =>
        value.Length <= CELL_WIDTH ? value.PadRight(CELL_WIDTH) : value[..(CELL_WIDTH - 1)] + ELLIPSIS;
}
