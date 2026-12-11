using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using XenoAtom.Terminal;

namespace Padctl.Shared.Output;

// what every result command does on stdout. pretty mode writes through Terminal so NO_COLOR and
// capability detection apply, the other modes write plain lines
static class ResultOutput
{
    const int LABEL_WIDTH = 12;

    public static void Json<T>(T value, JsonTypeInfo<T> shape) => Console.Out.WriteLine(JsonSerializer.Serialize(value, shape));

    public static void Line(RunContext run, string text)
    {
        if (run.Mode == OutputMode.Pretty)
        {
            Terminal.WriteLine(ControlChars.Clean(text));
            return;
        }

        Console.Out.WriteLine(ControlChars.Clean(text));
    }

    // `label value`, with the label dimmed and padded to one column on a terminal
    public static void Fact(RunContext run, string label, string value)
    {
        if (run.Mode == OutputMode.Pretty)
        {
            Terminal.WriteMarkupLine($"[dim]{label,-LABEL_WIDTH}[/] {MarkupText.Escape(value)}");
            return;
        }

        Console.Out.WriteLine($"{label} {ControlChars.Clean(value)}");
    }

    // pretty mode ends every run with one summary line, agent mode gets the same words in its footer
    public static void Summarize(RunContext run, string summary)
    {
        run.Summary = summary;
        if (run.Mode == OutputMode.Pretty)
        {
            run.Reporter.Finish(true, summary, run.Elapsed);
        }
    }
}