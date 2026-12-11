using Padctl.Layouts;
using Padctl.Shared.Output;

namespace Padctl.Tests;

// a hostile key name or typo must not put escape bytes into plain output
public class ControlCharsTests
{
    const char ESCAPE = '\u001b';

    static readonly FakePad Hostile = FakePad.Holding(new Layout([new LayoutLayer("L\u001b[2J",
    [
        new LayoutKey("evil\u001b]0;pwn\u0007", Text: "a\u001b[31mb"),
        .. Enumerable.Repeat(new LayoutKey(), 8),
    ])]));

    [Test]
    public async Task Clean_replaces_control_bytes_and_keeps_newlines_and_text()
    {
        await Assert.That(ControlChars.Clean("a\u001b[31mb\u007f\u009bc\r")).IsEqualTo("a?[31mb??c?");
        await Assert.That(ControlChars.Clean("line one\n\tline two é")).IsEqualTo("line one\n\tline two é");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    [Arguments("show")]
    [Arguments("dump")]
    public async Task Plain_output_has_no_escape_byte_for_a_hostile_key_name(string command)
    {
        var run = await InProcess.PlainAsync(Hostile, command);

        await Assert.That(run.ExitCode).IsEqualTo(0);
        await Assert.That(run.Stdout.Contains(ESCAPE)).IsFalse();
        await Assert.That(run.Stdout).Contains("evil?]0;pwn?");
    }

    [Test, NotInParallel(InProcess.CONSOLE)]
    public async Task Plain_error_has_no_escape_byte_for_hostile_input()
    {
        var run = await InProcess.RunAsync(TestEnv.Create(Path.GetTempPath(), stdoutRedirected: true), FakePad.Blank(), "apply", "no\u001b[31mpe.json");

        await Assert.That(run.ExitCode).IsEqualTo(2);
        await Assert.That(run.Stderr.Contains(ESCAPE)).IsFalse();
    }
}