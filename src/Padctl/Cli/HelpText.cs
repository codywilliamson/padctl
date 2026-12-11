namespace Padctl.Cli;

// copy-pasteable examples for agents, kept apart from the wiring
static class HelpText
{
    // two lines, so nothing wraps at 80 columns
    static readonly string[] ExitCodes =
    [
        "Exit codes: 0 ok, 1 failed, 2 usage, 3 cancelled, 4 declined,",
        "            5 no pad, 6 pad error",
    ];

    public static readonly string[] RootExamples =
    [
        "Examples:",
        "  padctl show",
        "  padctl export > layout.json",
        "  padctl apply layout.json --yes",
        "  padctl info --json",
        "  padctl skill > ~/.claude/skills/padctl/SKILL.md",
        "",
        .. ExitCodes,
        "More: padctl help <command>",
    ];

    static readonly Dictionary<string, string[]> CommandExamples = new()
    {
        ["info"] =
        [
            "padctl info                    key count, firmware and layers",
            "padctl info --json             one json object",
        ],
        ["show"] =
        [
            "padctl show                    draw what the pad holds",
            "padctl show layout.json        draw a layout file, no pad needed",
            "padctl show --open             the same grid as a page in the browser",
            "padctl show --json             one json object, a title and detail per key",
        ],
        ["export"] =
        [
            "padctl export > layout.json    save the pad as a layout file, also your backup",
            "padctl export --json           the same file on one line",
        ],
        ["apply"] =
        [
            "padctl apply layout.json       dry run: list the changes, write nothing",
            "padctl apply layout.json --yes store the layout, read it back and verify",
            "padctl apply layout.json --json",
        ],
        ["dump"] =
        [
            "padctl dump                    every key as raw type and value bytes",
            "padctl dump --verbose          also print each frame sent and received",
        ],
        ["listen"] =
        [
            "padctl listen                  print key events until ctrl+c",
            "padctl listen --seconds 5 --json",
        ],
        ["doctor"] =
        [
            "padctl doctor                  is the pad plugged in and answering",
            "padctl doctor --json           one json line per check, then a done line",
        ],
        ["skill"] = ["padctl skill > ~/.claude/skills/padctl/SKILL.md"],
        ["help"] = ["padctl help apply"],
    };

    // appended under a command's flags, so `padctl apply --help` ends with things to paste
    public static IEnumerable<string> CommandHelp(string command)
    {
        if (!CommandExamples.TryGetValue(command, out var lines))
        {
            yield break;
        }

        yield return "";
        yield return "Examples:";
        foreach (var line in lines)
        {
            yield return $"  {line}";
        }

        yield return "";
        foreach (var line in ExitCodes)
        {
            yield return line;
        }
    }
}