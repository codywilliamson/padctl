using System.Text.Json;
using Padctl.Layouts;

namespace Padctl.Tests;

// plain and json output of every command against a fake pad, as the exact text an agent or a log would see
public class CommandSnapshotTests
{
    const string PLUG_IN = "fix: plug in the Vaydeer 9-key keypad (usb 0483:5752)";
    const string MUTE_CHANGE = "layer 0 key 0: unassigned -> chord win+alt+k 'Mute'";

    static readonly Layout MuteLayout = new([new LayoutLayer("Layer1",
    [
        new LayoutKey("Mute", Chord: ["win", "alt", "k"]),
        .. Enumerable.Repeat(new LayoutKey(), 8),
    ])]);

    static TempDir MuteFile(out string name)
    {
        var dir = TempDir.Create();
        name = "mute.json";
        dir.Write(name, JsonSerializer.Serialize(MuteLayout, LayoutJson.Default.Layout));
        return dir;
    }

    static Task<Captured> RunIn(TempDir dir, FakePad pad, params string[] args) =>
        InProcess.RunAsync(TestEnv.Create(dir.Path, stdoutRedirected: true), pad, args);

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Info_plain()
    {
        var run = await InProcess.PlainAsync(FakePad.Blank(), "info");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stderr).IsEmpty();
        await Assert.That(run.Stdout.Lf()).IsEqualTo("""
            keys 9
            firmware 1.1.1
            bootloader 0.2.1
            active_layer 0
            layers 1
            max_layers 6

            """.Lf());
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Info_json()
    {
        var run = await InProcess.PlainAsync(FakePad.Blank(), "info", "--json");

        await Assert.That(run.Stdout.Lf()).IsEqualTo(
            """{"keys":9,"firmware":"1.1.1","bootloader":"0.2.1","active_layer":0,"layers":1,"max_layers":6}""" + "\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task No_pad_is_exit_5_with_a_fix()
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), "info");

        await Assert.That(run.ExitCode).IsEqualTo(5);
        await Assert.That(run.Stdout).IsEmpty();
        await Assert.That(run.Stderr.Lf()).IsEqualTo($"padctl: keypad not found\n  {PLUG_IN}\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task No_pad_in_json_mode_is_json_on_stderr()
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), "export", "--json");

        await Assert.That(run.ExitCode).IsEqualTo(5);
        await Assert.That(run.Stdout).IsEmpty();
        await Assert.That(run.Stderr.Lf()).IsEqualTo($$"""{"error":"keypad not found","hint":"{{PLUG_IN}}","exit_code":5}""" + "\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Show_plain_draws_the_pad()
    {
        var run = await InProcess.PlainAsync(FakePad.Holding(MuteLayout), "show");
        var lines = run.Stdout.Lf().Split('\n', StringSplitOptions.RemoveEmptyEntries);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(lines.Length).IsEqualTo(14);
        await Assert.That(lines[0]).IsEqualTo("layer 0 'Layer1'");
        await Assert.That(lines[3]).StartsWith("│ Mute ");
        await Assert.That(lines[4]).StartsWith("│ win+alt+k ");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Show_json_has_a_title_and_detail_per_key()
    {
        var run = await InProcess.PlainAsync(FakePad.Holding(MuteLayout), "show", "--json");

        using var json = JsonDocument.Parse(run.Stdout);
        var layer = json.RootElement.GetProperty("layers")[0];
        await Assert.That(layer.GetProperty("columns").GetInt32()).IsEqualTo(3);
        await Assert.That(layer.GetProperty("keys").GetArrayLength()).IsEqualTo(9);
        await Assert.That(layer.GetProperty("keys")[0].GetRawText()).IsEqualTo("""{"number":0,"title":"Mute","detail":"win+alt+k"}""");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Show_reads_a_file_without_touching_the_pad()
    {
        using var dir = MuteFile(out var file);
        var run = await RunIn(dir, FakePad.Missing(), "show", file, "--agent");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout).Contains("win+alt+k");
        await Assert.That(Normalize.Text(run.Stderr)).IsEqualTo("show: 1 layer, 9 keys, <t>\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Dump_plain_is_one_line_per_key()
    {
        var run = await InProcess.PlainAsync(FakePad.Holding(MuteLayout), "dump");
        var lines = run.Stdout.Lf().Split('\n', StringSplitOptions.RemoveEmptyEntries);

        await Assert.That(lines.Length).IsEqualTo(10);
        await Assert.That(lines[1]).IsEqualTo("key 0 type 1 sub 255 trigger 0 name 'Mute' values 5b124b");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Verbose_traces_every_frame_on_stderr()
    {
        var run = await InProcess.PlainAsync(FakePad.Blank(), "info", "--verbose");

        await Assert.That(run.Stderr.Lf()).StartsWith("    | > 600060\n    | < 600c00");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Apply_without_yes_lists_the_changes_and_writes_nothing()
    {
        using var dir = MuteFile(out var file);
        var pad = FakePad.Blank();
        var run = await RunIn(dir, pad, "apply", file);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout.Lf()).IsEqualTo($"change {MUTE_CHANGE}\nwritten false\n");
        await Assert.That(run.Stderr.Lf()).IsEqualTo("dry run: 1 change not written, pass --yes to write them\n");
        await Assert.That(pad.Layout.Layers[0].Keys[0].Chord).IsNull();
        await Assert.That(pad.Disconnects).IsEqualTo(1);
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Apply_with_yes_stores_the_layout_and_verifies()
    {
        using var dir = MuteFile(out var file);
        var pad = FakePad.Blank();
        var run = await RunIn(dir, pad, "apply", file, "--yes", "--agent");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout.Lf()).IsEqualTo($"change {MUTE_CHANGE}\nwritten true\n");
        await Assert.That(Normalize.Text(run.Stderr)).IsEqualTo("apply: wrote 1 change, read back and verified, <t>\n");
        await Assert.That(string.Join('+', pad.Layout.Layers[0].Keys[0].Chord!)).IsEqualTo("win+alt+k");
        await Assert.That(pad.Disconnects).IsEqualTo(pad.Connects);
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Apply_json_is_one_object()
    {
        using var dir = MuteFile(out var file);
        var run = await RunIn(dir, FakePad.Blank(), "apply", file, "--json");

        await Assert.That(run.Stderr).IsEmpty();
        await Assert.That(run.Stdout.Lf()).IsEqualTo($$"""{"changes":["{{MUTE_CHANGE}}"],"written":false,"verified":false}""" + "\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Apply_twice_has_nothing_to_change()
    {
        using var dir = MuteFile(out var file);
        var run = await RunIn(dir, FakePad.Holding(MuteLayout), "apply", file, "--yes", "--agent");

        await Assert.That(run.Stdout.Lf()).IsEqualTo("written false\n");
        await Assert.That(Normalize.Text(run.Stderr)).IsEqualTo("apply: nothing to change, <t>\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task A_pad_that_drops_the_write_fails_the_read_back()
    {
        using var dir = MuteFile(out var file);
        var run = await RunIn(dir, FakePad.Deaf(), "apply", file, "--yes");

        await Assert.That(run.ExitCode).IsEqualTo(6);
        await Assert.That(run.Stderr.Lf()).IsEqualTo(
            $"warning: not stored: {MUTE_CHANGE}\npadctl: the pad holds something other than the layout in 1 place\n  try: padctl export\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task A_bad_layout_stops_before_the_pad_is_opened()
    {
        using var dir = TempDir.Create();
        dir.Write("bad.json", """{"layers":[{"name":"Layer1","keys":[{"chord":["hyper"]}]}]}""");
        var pad = FakePad.Blank(keys: 1);
        var run = await RunIn(dir, pad, "apply", "bad.json", "--yes");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stderr.Lf()).IsEqualTo(
            "padctl: layer 0 key 0 has unknown key 'hyper'\n  fix: names look like ctrl, shift, alt, win, a, 7, f5, enter\n");
        await Assert.That(pad.Layout.Layers[0].Keys[0].Chord).IsNull();
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task A_missing_layout_file_names_the_next_command()
    {
        using var dir = TempDir.Create();
        var run = await RunIn(dir, FakePad.Blank(), "apply", "nope.json", "--json");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stderr.Lf()).IsEqualTo(
            """{"error":"layout file 'nope.json' does not exist","hint":"try: padctl export > layout.json","exit_code":2}""" + "\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task The_readme_example_is_stored_whole()
    {
        var example = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "examples", "mute.json"));
        using var dir = TempDir.Create();
        dir.Write("layout.json", example);
        var pad = FakePad.Blank();

        var applied = await RunIn(dir, pad, "apply", "layout.json", "--yes");
        var again = await RunIn(dir, pad, "apply", "layout.json", "--agent");
        var exported = await RunIn(dir, pad, "export", "--json");

        // a chord, unicode text and a macro, written through the real packets and read back
        await Assert.That(applied.ExitCode).IsEqualTo(0);
        await Assert.That(Normalize.Text(again.Stderr)).IsEqualTo("apply: nothing to change, <t>\n");
        var keys = JsonSerializer.Deserialize(exported.Stdout, LayoutJson.Default.Layout)!.Layers[0].Keys;
        await Assert.That(keys[3].Text).IsEqualTo("¯\\_(ツ)_/¯");
        await Assert.That(keys[4].Macro!.Steps.Count).IsEqualTo(10);
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Export_prints_an_indented_layout_file()
    {
        var run = await InProcess.PlainAsync(FakePad.Holding(MuteLayout), "export");

        await Assert.That(run.Stdout.Lf()).StartsWith("{\n  \"layers\": [");
        await Assert.That(JsonSerializer.Deserialize(run.Stdout, LayoutJson.Default.Layout)!.Layers[0].Keys[0].Name).IsEqualTo("Mute");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Listen_prints_each_event_then_the_count()
    {
        var pad = FakePad.Blank();
        pad.Events.Add(FakePad.KeyEvent(0, 3, 1));
        pad.Events.Add(new byte[65]);
        var run = await InProcess.PlainAsync(pad, "listen", "--seconds", "1");
        var lines = run.Stdout.Lf().Split('\n', StringSplitOptions.RemoveEmptyEntries);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stderr.Lf()).IsEqualTo("listening (connected)\n");
        await Assert.That(lines.Length).IsEqualTo(3);
        await Assert.That(lines[0]).Matches(@"^event \d+\.\d layer 0 key 3 kind 1 raw 00fb03000301[0-9a-f]+$");
        await Assert.That(lines[1]).Matches(@"^event \d+\.\d undecoded raw 0+$");
        await Assert.That(lines[2]).IsEqualTo("events 2");
        await Assert.That(pad.Disconnects).IsEqualTo(1);
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Listen_json_is_one_object_per_event()
    {
        var pad = FakePad.Blank();
        pad.Events.Add(FakePad.KeyEvent(0, 3, 1));
        var run = await InProcess.PlainAsync(pad, "listen", "--seconds", "1", "--json");
        var lines = run.Stdout.Lf().Split('\n', StringSplitOptions.RemoveEmptyEntries);

        await Assert.That(lines.Length).IsEqualTo(1);
        using var json = JsonDocument.Parse(lines[0]);
        await Assert.That(json.RootElement.GetProperty("key").GetInt32()).IsEqualTo(3);
        await Assert.That(json.RootElement.GetProperty("raw").GetString()).StartsWith("00fb03");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Bad_seconds_is_a_usage_error_with_a_next_command()
    {
        var run = await InProcess.PlainAsync(FakePad.Blank(), "listen", "--seconds", "soon");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stderr.Lf()).IsEqualTo("padctl: invalid seconds 'soon'\n  try: padctl listen --seconds 5\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Doctor_plain()
    {
        var run = await InProcess.PlainAsync(FakePad.Blank(), "doctor");

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout).Contains("1.1.1, bootloader 0.2.1, 1 of 6 layers, 9 keys");
        await Assert.That(Normalize.Text(run.Stdout)).IsEqualTo("""
            doctor
              looking for  Vaydeer 9-key keypad, usb 0483:5752
            ok pad (<t>)  <version>
            ok firmware (<t>)  <version>
            ok events (<t>)  <version>
            done: all checks passed (<t>)

            """.Lf());
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Doctor_without_a_pad_fails_one_check_and_skips_the_rest()
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), "doctor");

        await Assert.That(run.ExitCode).IsEqualTo(1);
        await Assert.That(Normalize.Text(run.Stdout)).IsEqualTo("""
            doctor
              looking for  Vaydeer 9-key keypad, usb 0483:5752
            FAILED pad (<t>)
            - firmware (skipped: no pad)
            - events (skipped: no pad)
            failed: 1 problem found (<t>)

            """.Lf());
        await Assert.That(run.Stderr.Lf()).IsEqualTo($"padctl: keypad not found\n  {PLUG_IN}\n");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Doctor_json_without_a_pad_carries_the_error_and_fix_on_the_step_line()
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), "doctor", "--json");

        await Assert.That(run.Stderr).IsEmpty();
        await Assert.That(Normalize.Json(run.Stdout)).IsEqualTo(
            $$"""
            {"event":"step","name":"pad","status":"failed","ms":0,"error":"keypad not found","hint":"{{PLUG_IN}}"}
            {"event":"step","name":"firmware","status":"skipped","ms":0,"detail":"<version>"}
            {"event":"step","name":"events","status":"skipped","ms":0,"detail":"<version>"}
            {"event":"done","ok":false,"summary":"1 problem found","ms":0}

            """.Lf());
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Version_has_the_rid()
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), "--version");

        await Assert.That(run.Stdout.Trim()).Matches(@"^0\.0\.0 \([a-z0-9.-]+\)$");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    [Arguments("info")]
    [Arguments("show")]
    [Arguments("export")]
    [Arguments("apply")]
    [Arguments("dump")]
    [Arguments("listen")]
    [Arguments("doctor")]
    public async Task Every_command_help_ends_with_examples_and_exit_codes(string command)
    {
        var run = await InProcess.PlainAsync(FakePad.Missing(), command, "--help");
        var text = run.Stdout.Lf();

        await Assert.That(text).Contains($"Examples:\n  padctl {command}");
        await Assert.That(text.TrimEnd()).EndsWith("Exit codes: 0 ok, 1 failed, 2 usage, 3 cancelled, 4 declined,\n            5 no pad, 6 pad error");
        await Assert.That(text.Split('\n').Max(line => line.Length)).IsLessThanOrEqualTo(80);
    }
}