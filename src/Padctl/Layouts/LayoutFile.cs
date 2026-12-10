using System.Text.Json;
using Padctl.Cli;
using Padctl.Protocol;

namespace Padctl.Layouts;

static class LayoutFile
{
    public static Layout Load(string path)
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
