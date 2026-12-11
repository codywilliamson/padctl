using Padctl.Layouts;

namespace Padctl.Features.Show;

// columns is how many keys make one row of the pad
sealed record ShowLayer(int Layer, string Name, int Columns, IReadOnlyList<KeyCard> Keys);

sealed record ShowResult(IReadOnlyList<ShowLayer> Layers)
{
    public static ShowResult From(Layout layout) => new([.. layout.Layers.Select((layer, index) =>
        new ShowLayer(index, layer.Name, KeyCard.Columns(layer.Keys.Count), [.. layer.Keys.Select((key, number) => KeyCard.For(number, key))]))]);
}