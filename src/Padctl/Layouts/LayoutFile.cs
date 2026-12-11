using System.Text.Json;
using Padctl.Shared;

namespace Padctl.Layouts;

static class LayoutFile
{
    const string EXPORT_HINT = "try: padctl export > layout.json";

    // messages name the path as it was typed, the file is read relative to the working directory
    public static Layout Load(string path, string currentDirectory)
    {
        var full = Path.GetFullPath(path, currentDirectory);
        if (!File.Exists(full))
        {
            throw PadctlException.Usage($"layout file '{path}' does not exist", EXPORT_HINT);
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(full), LayoutJson.Default.Layout)
                ?? throw PadctlException.Usage($"layout file '{path}' is empty", EXPORT_HINT);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw PadctlException.Usage($"can't read layout file '{path}': {e.Message}", EXPORT_HINT);
        }
        catch (JsonException e)
        {
            throw PadctlException.Usage($"layout file '{path}' is not valid: {e.Message}");
        }
    }

    public static string Counts(Layout layout) =>
        $"{Plural(layout.Layers.Count, "layer")}, {Plural(layout.Layers.Sum(layer => layer.Keys.Count), "key")}";

    static string Plural(int count, string singular) => count == 1 ? $"{count} {singular}" : $"{count} {singular}s";
}