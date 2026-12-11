using System.Text.Json;
using System.Text.RegularExpressions;
using Padctl.E2E.Harness;

namespace Padctl.E2E.Cli;

// drives the published native exe, docs/specs/cli.md is the contract.
// ci has no pad and a dev machine may, so tests that reach for the pad accept both outcomes and check each one's shape
public class CliTests
{
    const byte ESCAPE = 0x1b;
    const int NO_PAD = 5;

    static readonly string Example = Path.Combine(NativeExe.RepoRoot(), "examples", "mute.json");

    [Test]
    public async Task Help_exits_zero_and_lists_the_commands()
    {
        var run = await PadctlProcess.RunAsync("--help");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        foreach (var command in (string[])["show", "export", "apply", "info", "dump", "listen", "doctor", "skill", "help"])
        {
            await Assert.That(run.Stdout).Contains($"  {command} ");
        }
    }

    [Test]
    public async Task Version_prints_a_version()
    {
        var run = await PadctlProcess.RunAsync("--version");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout.Trim()).Matches(@"^\d+\.\d+\.\d+ \([a-z0-9.-]+\)$");
    }

    [Test]
    public async Task Show_file_plain_has_no_escape_bytes()
    {
        var run = await PadctlProcess.RunAsync("show", Example, "--plain");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Lines[0]).IsEqualTo("layer 0 'Layer1'");
        await Assert.That(run.Stdout).Contains("win+alt+k");
        await Assert.That(run.Stdout).Contains("¯\\_(ツ)_/¯");
        await Assert.That(run.StdoutBytes.Contains(ESCAPE)).IsFalse();
    }

    [Test]
    public async Task Show_file_json_is_one_parsable_object()
    {
        var run = await PadctlProcess.RunAsync("show", Example, "--json");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Lines.Length).IsEqualTo(1);
        using var json = JsonDocument.Parse(run.Lines[0]);
        var keys = json.RootElement.GetProperty("layers")[0].GetProperty("keys");
        await Assert.That(keys.GetArrayLength()).IsEqualTo(9);
        await Assert.That(keys[0].GetProperty("detail").GetString()).IsEqualTo("win+alt+k");
    }

    [Test]
    public async Task A_missing_layout_file_is_a_usage_error_with_a_hint()
    {
        var run = await PadctlProcess.RunAsync("apply", "definitely-not-a-layout.json");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stdout).IsEmpty();
        await Assert.That(run.Stderr).Contains("does not exist");
        await Assert.That(run.Stderr).Contains("  try: padctl export > layout.json");
    }

    [Test]
    public async Task Json_errors_are_json_on_stderr()
    {
        var run = await PadctlProcess.RunAsync("apply", "definitely-not-a-layout.json", "--json");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stdout).IsEmpty();
        using var json = JsonDocument.Parse(run.Stderr.Trim());
        await Assert.That(json.RootElement.GetProperty("error").GetString()).Contains("does not exist");
        await Assert.That(json.RootElement.GetProperty("hint").GetString()).StartsWith("try: padctl export");
        await Assert.That(json.RootElement.GetProperty("exit_code").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task Apply_without_a_file_is_a_usage_error()
    {
        var run = await PadctlProcess.RunAsync("apply");

        await Assert.That(run.ExitCode).IsEqualTo(2);
    }

    [Test]
    public async Task Unknown_command_is_a_usage_error()
    {
        var run = await PadctlProcess.RunAsync("frobnicate");

        await Assert.That(run.ExitCode).IsEqualTo(2);
    }

    [Test]
    public async Task Bad_seconds_is_a_usage_error_with_a_next_command()
    {
        var run = await PadctlProcess.RunAsync("listen", "--seconds", "soon");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stderr).Contains("try: padctl listen --seconds 5");
    }

    [Test]
    public async Task Agent_env_prints_plain_output_and_a_summary_footer_on_stderr()
    {
        var run = await PadctlProcess.RunAsync(["show", Example], agent: true);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.StdoutBytes.Contains(ESCAPE)).IsFalse();
        await Assert.That(run.Stderr.Contains((char)ESCAPE)).IsFalse();
        await Assert.That(run.Stderr.Trim()).Matches(@"^show: 1 layer, 9 keys, \d+ms$");
    }

    [Test]
    public async Task Agent_flag_works_without_the_env_var()
    {
        var run = await PadctlProcess.RunAsync("show", Example, "--agent");

        await Assert.That(run.Stderr).Contains("show: 1 layer, 9 keys");
    }

    [Test]
    public async Task Info_json_is_the_pad_or_a_json_error_that_says_to_plug_it_in()
    {
        var run = await PadctlProcess.RunAsync("info", "--json");

        await Assert.That(run.StdoutBytes.Contains(ESCAPE)).IsFalse();
        if (run.ExitCode == 0)
        {
            using var info = JsonDocument.Parse(run.Lines[0]);
            await Assert.That(info.RootElement.GetProperty("keys").GetInt32()).IsGreaterThan(0);
            await Assert.That(info.RootElement.GetProperty("firmware").GetString()).Matches(@"^\d+\.\d+\.\d+$");
            return;
        }

        await Assert.That(run.ExitCode).IsEqualTo(NO_PAD);
        await Assert.That(run.Stdout).IsEmpty();
        using var error = JsonDocument.Parse(run.Stderr.Trim());
        await Assert.That(error.RootElement.GetProperty("error").GetString()).IsEqualTo("keypad not found");
        await Assert.That(error.RootElement.GetProperty("hint").GetString()).StartsWith("fix: plug in");
        await Assert.That(error.RootElement.GetProperty("exit_code").GetInt32()).IsEqualTo(NO_PAD);
    }

    [Test]
    public async Task Doctor_json_is_one_object_per_check_then_a_done_line()
    {
        var run = await PadctlProcess.RunAsync("doctor", "--json");

        await Assert.That(run.StdoutBytes.Contains(ESCAPE)).IsFalse();
        var lines = run.Lines.Select(line => JsonDocument.Parse(line).RootElement).ToArray();
        await Assert.That(lines.Length).IsEqualTo(4);
        await Assert.That(lines[0].GetProperty("event").GetString()).IsEqualTo("step");
        await Assert.That(lines[0].GetProperty("name").GetString()).IsEqualTo("pad");
        await Assert.That(lines[^1].GetProperty("event").GetString()).IsEqualTo("done");

        // exit 0 with every check ok, or exit 1 with the pad check failed and a fix on the same line
        var ok = lines[^1].GetProperty("ok").GetBoolean();
        await Assert.That(run.ExitCode).IsEqualTo(ok ? 0 : 1);
        await Assert.That(lines[0].GetProperty("status").GetString()).IsEqualTo(ok ? "ok" : "failed");
        if (!ok)
        {
            await Assert.That(lines[0].GetProperty("hint").GetString()).StartsWith("fix: ");
        }
    }

    [Test]
    public async Task Help_has_examples_and_the_exit_codes()
    {
        var run = await PadctlProcess.RunAsync("--help");

        await Assert.That(run.Stdout).Contains("Examples:");
        await Assert.That(run.Stdout).Contains("padctl apply layout.json --yes");
        await Assert.That(run.Stdout).Contains("Exit codes: 0 ok, 1 failed, 2 usage");
        await Assert.That(run.Stdout).Contains("5 no pad, 6 pad error");
        await Assert.That(run.Lines.Length).IsLessThan(40);
    }

    [Test]
    public async Task Help_for_a_command_has_flags_and_examples()
    {
        var run = await PadctlProcess.RunAsync("help", "apply");
        var direct = await PadctlProcess.RunAsync("apply", "--help");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout).Contains("--yes");
        await Assert.That(run.Stdout).Contains("Examples:");
        await Assert.That(run.Stdout).IsEqualTo(direct.Stdout);
    }

    [Test]
    public async Task Skill_prints_frontmatter_and_covers_every_command_in_help()
    {
        var skill = await PadctlProcess.RunAsync("skill");
        var help = await PadctlProcess.RunAsync("--help");

        await Assert.That(skill.ExitCode).IsEqualTo(0);
        await Assert.That(skill.Stdout).StartsWith("---");
        await Assert.That(skill.Stdout).Contains("name: padctl");
        await Assert.That(skill.Stdout).Contains("description: Use when");

        // two-space indent plus a name is a command line, option lines start with a dash
        var commands = help.Stdout.Split('\n')
            .Select(line => Regex.Match(line, @"^  ([a-z][a-z-]*)\s{2,}\S"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToArray();
        await Assert.That(commands).Contains("apply");
        await Assert.That(commands.Length).IsEqualTo(9);
        foreach (var command in commands)
        {
            await Assert.That(skill.Stdout).Contains($"padctl {command}");
        }
    }

    [Test]
    public async Task Skill_documents_every_exit_code_the_help_lists()
    {
        var skill = await PadctlProcess.RunAsync("skill");

        foreach (var code in Enumerable.Range(0, 7))
        {
            await Assert.That(skill.Stdout).Contains($"| {code} |");
        }
    }
}