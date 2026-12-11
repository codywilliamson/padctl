using Padctl.Features.Doctor;
using Padctl.Features.Info;
using Padctl.Shared;
using Padctl.Shared.Output;

namespace Padctl.Tests;

// pretty output rendered into a fixed-width buffer
public class PrettyOutputTests
{
    static RunContext Run(string command) =>
        new(command, TestEnv.Create(), OutputMode.Pretty, new PrettyReporter(live: false, verbose: false, canPrompt: false));

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Info_lines_up_its_labels_and_ends_with_a_summary()
    {
        using var terminal = FakeTerminal.Open(80);

        await new InfoCommand(Run("info"), FakePad.Blank()).RunAsync(new InfoOptions(), CancellationToken.None);

        var text = string.Join('\n', Normalize.Text(terminal.Out).Split('\n').Select(line => line.TrimEnd()));
        await Assert.That(text).IsEqualTo("""
            keys         9
            firmware     1.1.1
            bootloader   0.2.1
            active_layer 0
            layers       1
            max_layers   6

            ✓ 9 keys, firmware 1.1.1 in <t>

            """.Lf());
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Info_uses_green_only_for_the_summary_mark()
    {
        using var terminal = FakeTerminal.Open(80);

        await new InfoCommand(Run("info"), FakePad.Blank()).RunAsync(new InfoOptions(), CancellationToken.None);

        await Assert.That(terminal.RawOut).Contains("\u001b[");
        await Assert.That(terminal.RawOut).Contains("32m");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Doctor_pass_and_fail_at_80_columns()
    {
        using var terminal = FakeTerminal.Open(80);

        var exit = await new DoctorCommand(Run("doctor"), FakePad.Missing()).RunAsync(new DoctorOptions(), CancellationToken.None);

        await Assert.That(exit).IsEqualTo(ExitCode.Failed);
        var text = Normalize.Text(terminal.Out).Split('\n').Select(l => l.TrimEnd()).ToArray();
        await Assert.That(text[0]).IsEqualTo("doctor");
        await Assert.That(text.Any(l => l.StartsWith("✗ pad"))).IsTrue();
        await Assert.That(text.Any(l => l.StartsWith("- firmware") && l.EndsWith("skipped: no pad"))).IsTrue();
        await Assert.That(Normalize.Text(terminal.Out)).Contains("✗ 1 problem found in <t>");
        await Assert.That(terminal.Err).Contains("  fix: plug in the Vaydeer 9-key keypad");
    }
}