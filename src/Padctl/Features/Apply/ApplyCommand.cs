using Padctl.Device;
using Padctl.Layouts;
using Padctl.Protocol;
using Padctl.Shared;
using Padctl.Shared.Json;
using Padctl.Shared.Output;

namespace Padctl.Features.Apply;

sealed record ApplyOptions(string Path, bool Yes);

// written is false for a dry run and when there was nothing to change
sealed record ApplyResult(IReadOnlyList<string> Changes, bool Written, bool Verified);

sealed class ApplyCommand(RunContext run, IPadPort pads)
{
    public async Task<ExitCode> RunAsync(ApplyOptions options, CancellationToken ct)
    {
        // a bad file stops here, before anything is sent to the pad
        var layout = LayoutFile.Load(options.Path, run.Env.CurrentDirectory);
        var result = await PadSession.RunAsync(pads, run.Reporter.Trace, (link, info) => ApplyAsync(link, info, layout, options.Yes, ct), ct);
        Write(result);

        var count = Durations.Plural(result.Changes.Count, "change");
        if (result.Changes.Count == 0)
        {
            ResultOutput.Summarize(run, "nothing to change");
        }
        else if (result.Written)
        {
            ResultOutput.Summarize(run, $"wrote {count}, read back and verified");
        }
        else
        {
            run.Summary = $"{count}, dry run";
            if (run.Mode != OutputMode.Json)
            {
                run.Reporter.Info($"dry run: {count} not written, pass --yes to write them");
            }
        }

        return ExitCode.Success;
    }

    async Task<ApplyResult> ApplyAsync(PadLink link, ProductInfo info, Layout layout, bool yes, CancellationToken ct)
    {
        var plan = ApplyPlan.Build(layout, info, await PadReader.ReadAllAsync(link, info, ct));
        if (plan.Changes.Count == 0 || !yes)
        {
            return new ApplyResult(plan.Changes, Written: false, Verified: false);
        }

        // an interrupted layer write would leave the pad half stored, so from here it runs to the end
        var lastLayer = (byte)(plan.Layers.Count - 1);
        for (byte layer = 0; layer < plan.Layers.Count; layer++)
        {
            await LayerWriter.WriteAsync(link, layer, lastLayer, plan.Layers[layer].Name, plan.Layers[layer].Keys, CancellationToken.None);
        }

        var stored = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], CancellationToken.None));
        var after = ApplyPlan.Build(layout, stored, await PadReader.ReadAllAsync(link, stored, CancellationToken.None));
        if (after.Changes.Count == 0)
        {
            return new ApplyResult(plan.Changes, Written: true, Verified: true);
        }

        foreach (var change in after.Changes)
        {
            run.Reporter.Warn($"not stored: {change}");
        }

        throw PadctlException.Device(
            $"the pad holds something other than the layout in {Durations.Plural(after.Changes.Count, "place")}", "try: padctl export");
    }

    void Write(ApplyResult result)
    {
        if (run.Mode == OutputMode.Json)
        {
            ResultOutput.Json(result, PadctlJson.Readable.ApplyResult);
            return;
        }

        foreach (var change in result.Changes)
        {
            ResultOutput.Line(run, $"change {change}");
        }

        ResultOutput.Line(run, $"written {(result.Written ? "true" : "false")}");
    }
}