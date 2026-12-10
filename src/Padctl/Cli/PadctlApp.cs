using Padctl.Features.Apply;
using Padctl.Features.Dump;
using Padctl.Features.Export;
using Padctl.Features.Info;
using Padctl.Features.Listen;
using Padctl.Features.Show;
using Padctl.Protocol;
using XenoAtom.CommandLine;

namespace Padctl.Cli;

sealed class PadctlApp(string version)
{
    // the parser reports bad args as 1, our "failed". an action that ran marks itself so its own exit code stands
    bool _ran;

    public async Task<ExitCode> RunAsync(string[] args, CancellationToken ct)
    {
        var trace = false;
        var seconds = 0;
        var passive = false;
        var yes = false;
        var open = false;
        var files = new List<string>();
        var app = new CommandApp("padctl")
        {
            new CommandUsage("Usage: {NAME} <command> [options]"),
            "",
            "  padctl show                     draw what each key does",
            "  padctl export > layout.json     save what the pad holds",
            "  padctl apply layout.json --yes  store an edited layout",
            "",
            new HelpOption(),
            new VersionOption(version),
            new Command("info", "Show keypad model, firmware and layers")
            {
                new HelpOption(),
                { "trace", "Print raw frames to stderr", _ => trace = true },
                (ctx, _) => Run(ctx, () => new InfoCommand(ctx.Out, Trace(ctx, trace)).RunAsync(ct)),
            },
            new Command("dump", "Read every key on every layer")
            {
                new HelpOption(),
                { "trace", "Print raw frames to stderr", _ => trace = true },
                (ctx, _) => Run(ctx, () => new DumpCommand(ctx.Out, Trace(ctx, trace)).RunAsync(ct)),
            },
            new Command("show", "Draw what each key does. Reads the pad, or a layout file if one is given")
            {
                new HelpOption(),
                { "open", "Open the drawing as a page in the browser", _ => open = true },
                { "<file>?", "Layout file to draw instead of the pad", files },
                (ctx, _) => Run(ctx, () => new ShowCommand(ctx.Out).RunAsync(new ShowOptions(files.FirstOrDefault(), open), ct)),
            },
            new Command("export", "Print the pad's layers as a layout file")
            {
                new HelpOption(),
                (ctx, _) => Run(ctx, () => new ExportCommand(ctx.Out).RunAsync(ct)),
            },
            new Command("apply", "Store a layout file on the pad. A dry run unless --yes is passed")
            {
                new HelpOption(),
                { "yes", "Write the changes", _ => yes = true },
                { "<file>", "Layout file from padctl export", files },
                (ctx, _) => Run(ctx, () => new ApplyCommand(ctx.Out).RunAsync(new ApplyOptions(files[0], yes), ct)),
            },
            new Command("listen", "Print key events as the keypad sends them")
            {
                new HelpOption(),
                { "seconds=", "Stop after {N} seconds (default: until ctrl+c)", (int v) => seconds = v },
                { "passive", "Don't send the connect command first", _ => passive = true },
                (ctx, _) => Run(ctx, () => new ListenCommand(ctx.Out, TimeProvider.System).RunAsync(new ListenOptions(seconds, passive), ct)),
            },
        };

        var exitCode = (ExitCode)await app.RunAsync(args);
        return exitCode != ExitCode.Success && !_ran ? ExitCode.Usage : exitCode;
    }

    static TextWriter? Trace(CommandRunContext ctx, bool trace) => trace ? ctx.Error : null;

    async ValueTask<int> Run(CommandRunContext ctx, Func<Task<ExitCode>> action)
    {
        _ran = true;
        try
        {
            return (int)await action();
        }
        catch (PadException e)
        {
            await ctx.Error.WriteLineAsync($"padctl: {e.Message}");
            if (e.Hint is not null)
            {
                await ctx.Error.WriteLineAsync($"hint: {e.Hint}");
            }

            return (int)e.ExitCode;
        }
    }
}
