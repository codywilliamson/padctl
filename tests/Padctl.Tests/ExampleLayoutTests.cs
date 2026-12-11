using System.Text.Json;
using Padctl.Features.Apply;
using Padctl.Layouts;
using Padctl.Protocol;
using Padctl.Shared;

namespace Padctl.Tests;

public class ExampleLayoutTests
{
    static readonly ProductInfo NineKeyPad = new(1, 9, "1.1.1", "0.2.1", 0, 1, 6);

    [Test]
    public async Task The_example_in_the_readme_plans_cleanly()
    {
        var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "examples", "mute.json"));
        var layout = JsonSerializer.Deserialize(json, LayoutJson.Default.Layout)!;

        var plan = ApplyPlan.Build(layout, NineKeyPad, []);

        await Assert.That(plan.Layers[0].Keys.Count).IsEqualTo(9);
        await Assert.That(Convert.ToHexStringLower(plan.Layers[0].Keys[0].Values)).IsEqualTo("5b124b");
    }

    [Test]
    public async Task A_layer_with_the_wrong_key_count_is_refused()
    {
        var layout = new Layout([new LayoutLayer("Layer1", [new LayoutKey()])]);

        await Assert.That(() => ApplyPlan.Build(layout, NineKeyPad, [])).Throws<PadctlException>().WithMessageContaining("1 keys");
    }

    [Test]
    public async Task More_layers_than_the_pad_holds_are_refused()
    {
        var keys = Enumerable.Repeat(new LayoutKey(), 9).ToList();
        var layout = new Layout([.. Enumerable.Repeat(new LayoutLayer("L", keys), 7)]);

        await Assert.That(() => ApplyPlan.Build(layout, NineKeyPad, [])).Throws<PadctlException>();
    }
}
