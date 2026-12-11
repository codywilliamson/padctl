using Padctl.Device;
using Padctl.Shared;
using Padctl.Shared.Json;
using Padctl.Shared.Output;

namespace Padctl.Features.Dump;

sealed record DumpOptions;

// values is hex, byte for byte what the pad stores
sealed record DumpKey(int Key, int Type, int SubType, int Trigger, string Name, string Values);

sealed record DumpLayer(int Layer, string Name, IReadOnlyList<DumpKey> Keys);

sealed record DumpResult(IReadOnlyList<DumpLayer> Layers);

sealed class DumpCommand(RunContext run, IPadPort pads)
{
    public async Task<ExitCode> RunAsync(DumpOptions options, CancellationToken ct)
    {
        var layers = await PadSession.RunAsync(pads, run.Reporter.Trace, (link, info) => PadReader.ReadAllAsync(link, info, ct), ct);
        var result = new DumpResult([.. layers.Select((layer, index) => new DumpLayer(index, layer.Name, [.. layer.Keys.Select(ToKey)]))]);
        if (run.Mode == OutputMode.Json)
        {
            ResultOutput.Json(result, PadctlJson.Readable.DumpResult);
        }
        else
        {
            WriteText(result);
        }

        ResultOutput.Summarize(run, $"{Durations.Plural(result.Layers.Count, "layer")}, {Durations.Plural(result.Layers.Sum(layer => layer.Keys.Count), "key")}");
        return ExitCode.Success;
    }

    static DumpKey ToKey(Protocol.KeySlot slot) =>
        new(slot.Key, slot.Type, slot.SubType, slot.Trigger, slot.Name, Convert.ToHexStringLower(slot.Values));

    void WriteText(DumpResult result)
    {
        foreach (var layer in result.Layers)
        {
            ResultOutput.Line(run, $"layer {layer.Layer} '{layer.Name}'");
            foreach (var key in layer.Keys)
            {
                ResultOutput.Line(run, $"key {key.Key} type {key.Type} sub {key.SubType} trigger {key.Trigger} name '{key.Name}' values {key.Values}");
            }
        }
    }
}