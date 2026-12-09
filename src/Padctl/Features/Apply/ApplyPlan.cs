using Padctl.Cli;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Protocol;

namespace Padctl.Features.Apply;

sealed record PlannedLayer(string Name, List<KeySlot> Keys);

// what a layout file would store, and how that differs from what the pad holds now
sealed record ApplyPlan(List<PlannedLayer> Layers, List<string> Changes)
{
    public static ApplyPlan Build(Layout layout, ProductInfo info, List<PadLayer> current)
    {
        if (layout.Layers is not { Count: > 0 } || layout.Layers.Count > info.MaxLayers)
        {
            throw new PadException($"layout has {layout.Layers?.Count ?? 0} layers, the pad takes 1 to {info.MaxLayers}", exitCode: ExitCode.Usage);
        }

        var planned = new List<PlannedLayer>();
        var changes = new List<string>();
        if (layout.Layers.Count != current.Count)
        {
            changes.Add($"layers: {current.Count} -> {layout.Layers.Count}");
        }

        for (byte layer = 0; layer < layout.Layers.Count; layer++)
        {
            var wanted = layout.Layers[layer];
            if (wanted.Keys is null || wanted.Keys.Count != info.KeyCount)
            {
                throw new PadException($"layer {layer} has {wanted.Keys?.Count ?? 0} keys, the pad has {info.KeyCount}", exitCode: ExitCode.Usage);
            }

            if (wanted.Name is null || wanted.Name.Length > LayoutCodec.MAX_NAME_LENGTH)
            {
                throw new PadException($"layer {layer} needs a name of at most {LayoutCodec.MAX_NAME_LENGTH} characters", exitCode: ExitCode.Usage);
            }

            var existing = layer < current.Count ? current[layer] : null;
            if (existing is not null && existing.Name != wanted.Name)
            {
                changes.Add($"layer {layer} name: '{existing.Name}' -> '{wanted.Name}'");
            }

            var slots = new List<KeySlot>();
            for (byte key = 0; key < wanted.Keys.Count; key++)
            {
                var slot = LayoutCodec.ToSlot(layer, key, wanted.Keys[key]);
                slots.Add(slot);
                var before = existing?.Keys[key];
                if (before is null || !before.SameAs(slot))
                {
                    changes.Add($"layer {layer} key {key}: {(before is null ? "new" : LayoutCodec.Describe(before))} -> {LayoutCodec.Describe(slot)}");
                }
            }

            planned.Add(new PlannedLayer(wanted.Name, slots));
        }

        return new ApplyPlan(planned, changes);
    }
}
