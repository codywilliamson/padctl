using System.Text.Json;
using Padctl.Cli;
using Padctl.Device;
using Padctl.Layouts;
using Padctl.Protocol;

namespace Padctl.Features.Apply;

sealed record ApplyOptions(string Path, bool Yes);

sealed class ApplyCommand(TextWriter output)
{
    public async Task<ExitCode> RunAsync(ApplyOptions options, CancellationToken ct)
    {
        var layout = Load(options.Path);
        using var link = PadLink.Open();
        await link.QueryAsync(PadCommand.CONNECT, [], ct);
        try
        {
            var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], ct));
            var plan = ApplyPlan.Build(layout, info, await PadReader.ReadAllAsync(link, info, ct));
            foreach (var change in plan.Changes)
            {
                await output.WriteLineAsync(change);
            }

            if (plan.Changes.Count == 0)
            {
                await output.WriteLineAsync("nothing to change");
                return ExitCode.Success;
            }

            if (!options.Yes)
            {
                await output.WriteLineAsync($"dry run: {plan.Changes.Count} changes not written, pass --yes to write them");
                return ExitCode.Success;
            }

            // an interrupted layer write would leave the pad half stored, so it runs to the end
            await WriteAsync(link, plan);
            return await VerifyAsync(link, layout, plan);
        }
        finally
        {
            await link.RequestAsync(PadCommand.DISCONNECT, [], CancellationToken.None);
        }
    }

    static async Task WriteAsync(PadLink link, ApplyPlan plan)
    {
        var lastLayer = (byte)(plan.Layers.Count - 1);
        for (byte layer = 0; layer < plan.Layers.Count; layer++)
        {
            await LayerWriter.WriteAsync(link, layer, lastLayer, plan.Layers[layer].Name, plan.Layers[layer].Keys, CancellationToken.None);
        }
    }

    async Task<ExitCode> VerifyAsync(PadLink link, Layout layout, ApplyPlan plan)
    {
        var info = ProductInfo.Parse(await link.QueryAsync(PadCommand.PRODUCT_INFO, [], CancellationToken.None));
        var after = ApplyPlan.Build(layout, info, await PadReader.ReadAllAsync(link, info, CancellationToken.None));
        if (after.Changes.Count == 0)
        {
            await output.WriteLineAsync($"wrote {plan.Changes.Count} changes, read back and verified");
            return ExitCode.Success;
        }

        foreach (var change in after.Changes)
        {
            await output.WriteLineAsync($"not stored: {change}");
        }

        throw new PadException($"the pad holds something other than the layout in {after.Changes.Count} places", "run: padctl export");
    }

    static Layout Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), LayoutJson.Default.Layout)
                ?? throw new PadException($"layout file '{path}' is empty", exitCode: ExitCode.Usage);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new PadException($"can't read layout file '{path}': {e.Message}", "make one with: padctl export > layout.json", ExitCode.Usage);
        }
        catch (JsonException e)
        {
            throw new PadException($"layout file '{path}' is not valid: {e.Message}", exitCode: ExitCode.Usage);
        }
    }
}
