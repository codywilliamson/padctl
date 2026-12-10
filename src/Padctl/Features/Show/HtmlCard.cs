using System.Net;
using System.Text;
using Padctl.Layouts;

namespace Padctl.Features.Show;

// one self-contained page, no scripts, prints cleanly
static class HtmlCard
{
    const string STYLE = """
        :root { color-scheme: light dark; --bg: #f2f1ee; --cap: #fff; --ink: #1c1c1a; --dim: #6b6a65; --edge: #d5d3cc; }
        @media (prefers-color-scheme: dark) { :root { --bg: #161615; --cap: #242422; --ink: #ecebe6; --dim: #9a988f; --edge: #3a3936; } }
        body { margin: 0; padding: 32px; background: var(--bg); color: var(--ink); font: 15px/1.35 system-ui, sans-serif; }
        h1 { font-size: 13px; font-weight: 600; letter-spacing: .04em; text-transform: uppercase; color: var(--dim); margin: 0 0 12px; }
        section { max-width: 560px; margin: 0 auto 32px; }
        .pad { display: grid; gap: 10px; }
        .key { aspect-ratio: 1; box-sizing: border-box; padding: 12px; border: 1px solid var(--edge); border-bottom-width: 4px;
               border-radius: 12px; background: var(--cap); display: flex; flex-direction: column; overflow: hidden; }
        .num { font-size: 12px; color: var(--dim); }
        .title { font-size: 18px; font-weight: 600; margin-top: auto; overflow-wrap: anywhere; }
        .detail { font: 13px ui-monospace, Consolas, monospace; color: var(--dim); overflow-wrap: anywhere; }
        .off .title, .off .detail { opacity: .5; }
        @media print { body { background: #fff; padding: 0; } }
        """;

    public static string Render(Layout layout)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><title>padctl keys</title>");
        html.AppendLine($"<style>\n{STYLE}\n</style></head><body>");
        for (var layer = 0; layer < layout.Layers.Count; layer++)
        {
            var keys = layout.Layers[layer].Keys;
            html.AppendLine($"<section><h1>layer {layer} &middot; {Escape(layout.Layers[layer].Name)}</h1>");
            html.AppendLine($"<div class=\"pad\" style=\"grid-template-columns: repeat({KeyCard.Columns(keys.Count)}, 1fr)\">");
            for (var number = 0; number < keys.Count; number++)
            {
                var card = KeyCard.For(number, keys[number]);
                var unassigned = keys[number] is { Chord: null, Text: null, Macro: null, Raw: null };
                html.AppendLine(
                    $"<div class=\"key{(unassigned ? " off" : "")}\"><span class=\"num\">{card.Number}</span>" +
                    $"<span class=\"title\">{Escape(card.Title)}</span><span class=\"detail\">{Escape(card.Detail)}</span></div>");
            }

            html.AppendLine("</div></section>");
        }

        html.AppendLine("</body></html>");
        return html.ToString();
    }

    static string Escape(string value) => WebUtility.HtmlEncode(value);
}
