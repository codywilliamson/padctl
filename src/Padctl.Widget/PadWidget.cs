using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Padctl.Device;
using Padctl.Features.Show;
using Padctl.Layouts;
using Padctl.Shared;
using static Microsoft.UI.Reactor.Factories;

namespace Padctl.Widget;

// what the last read of the pad gave: a snapshot, or why there is none
sealed record PadView(PadSnapshot? Snapshot, string? Problem);

sealed class PadWidget : Component
{
    const string TRAY_KEY = "padwidget-tray";
    const string TOOLTIP = "padwidget: click to show or hide your keys";
    const double KEY_SIZE = 124;
    const double KEY_GAP = 8;
    const double DIM = 0.6;

    // hints carry a label for the cli, "fix: plug it in". the window shows the words after it
    const string HINT_LABEL_END = ": ";

    static readonly WindowIcon Glyph = TrayGlyph.Create();

    public override Element Render()
    {
        var (view, setView) = UseState<PadView?>(null, threadSafe: true);
        var (layer, setLayer) = UseState(0);
        var window = UseWindow();
        var tray = UseTrayIcon(new TrayIconSpec(Glyph, TOOLTIP, WindowKey.Of(TRAY_KEY)));

        void Reload() => _ = Task.Run(async () =>
        {
            var read = await ReadPadAsync();
            setView(read);
        });

        UseEffect(Reload, 0);

        UseEffect(
            () =>
            {
                if (window is null || tray is null)
                {
                    return () => { };
                }

                void Toggle(object? sender, EventArgs e)
                {
                    if (window.IsVisible)
                    {
                        window.Hide();
                        return;
                    }

                    window.Show();
                    window.Activate();
                    Reload();
                }

                void Menu(object? sender, EventArgs e) => tray.ShowFlyout(VStack(
                    Button("Read the pad again", () =>
                    {
                        tray.HideFlyout();
                        Reload();
                    }),
                    Button("Quit padwidget", () => ReactorApp.Exit(0))).Padding(12));

                // closing the widget puts it back in the tray. quit is on the tray menu
                void KeepAlive(object? sender, WindowClosingEventArgs e)
                {
                    if (e.Reason == WindowCloseReason.UserClosed)
                    {
                        e.Cancel = true;
                        window.Hide();
                    }
                }

                tray.Click += Toggle;
                tray.RightClick += Menu;
                window.Closing += KeepAlive;
                return () =>
                {
                    tray.Click -= Toggle;
                    tray.RightClick -= Menu;
                    window.Closing -= KeepAlive;
                };
            },
            tray ?? (object)"no tray");

        // an element with no background lets the pointer fall through, so the whole surface is painted and marked draggable
        return Border(Body(view, layer, setLayer, () => window?.Hide()).Padding(14))
            .Set(surface => surface.Background ??= new SolidColorBrush(Colors.Transparent))
            .Drag(true);
    }

    static Element Body(PadView? view, int layer, Action<int> setLayer, Action hide)
    {
        if (view is null)
        {
            return Caption("reading the keypad...").Center();
        }

        if (view.Snapshot is not { } snapshot)
        {
            return VStack(BodyStrong("No keypad"), Caption(view.Problem ?? "").Opacity(DIM)).Center();
        }

        var layers = snapshot.Layout.Layers;
        var shown = layers[Math.Min(layer, layers.Count - 1)];
        var index = layers.IndexOf(shown);
        return VStack(
            10,
            HStack(
                BodyStrong(shown.Name).VAlign(VerticalAlignment.Center),
                Caption($"layer {index + 1} of {layers.Count}").Opacity(DIM).VAlign(VerticalAlignment.Center),
                When(layers.Count > 1, () => Button("Next layer", () => setLayer((index + 1) % layers.Count))),
                Button("Hide", hide)),
            Keys(shown));
    }

    static Element Keys(LayoutLayer layer)
    {
        var columns = KeyCard.Columns(layer.Keys.Count);
        var rows = new List<Element>();
        for (var start = 0; start < layer.Keys.Count; start += columns)
        {
            var row = Enumerable.Range(start, Math.Min(columns, layer.Keys.Count - start))
                .Select(number => Key(KeyCard.For(number, layer.Keys[number]), IsUnassigned(layer.Keys[number])))
                .ToArray();
            rows.Add(HStack(KEY_GAP, row));
        }

        return VStack(KEY_GAP, [.. rows]);
    }

    static Element Key(KeyCard card, bool unassigned) =>
        Card(VStack(
                2,
                Caption(card.Number.ToString()).Opacity(DIM),
                BodyStrong(card.Title).Set(text => text.TextWrapping = TextWrapping.Wrap),
                Caption(card.Detail).Opacity(DIM).Set(text => text.TextWrapping = TextWrapping.Wrap)))
            .Padding(10)
            .Size(KEY_SIZE, KEY_SIZE)
            .Opacity(unassigned ? DIM : 1)
            .WithKey($"key-{card.Number}");

    static bool IsUnassigned(LayoutKey key) => key is { Chord: null, Text: null, Macro: null, Raw: null };

    static async Task<PadView> ReadPadAsync()
    {
        try
        {
            return new PadView(await PadReader.ReadSnapshotAsync(new HidPadPort(), CancellationToken.None), null);
        }
        catch (PadctlException e)
        {
            return new PadView(null, e.Hint is null ? e.Message : $"{e.Message}. {e.Hint[(e.Hint.IndexOf(HINT_LABEL_END, StringComparison.Ordinal) + HINT_LABEL_END.Length)..]}");
        }
    }
}
