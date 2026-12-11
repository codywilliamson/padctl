using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Padctl.Features.Apply;
using Padctl.Features.Dump;
using Padctl.Features.Info;
using Padctl.Features.Listen;
using Padctl.Features.Show;

namespace Padctl.Shared.Json;

// every json shape the cli prints goes through this source-generated context. layout files have their own, LayoutJson
[JsonSerializable(typeof(PadInfo))]
[JsonSerializable(typeof(ShowResult))]
[JsonSerializable(typeof(ApplyResult))]
[JsonSerializable(typeof(DumpResult))]
[JsonSerializable(typeof(ListenEvent))]
[JsonSerializable(typeof(ErrorLine))]
[JsonSerializable(typeof(StepLine))]
[JsonSerializable(typeof(DoneLine))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
sealed partial class PadctlJson : JsonSerializerContext
{
    // the default encoder writes ' as \u0027, which makes error lines hard to read. this is a terminal, not html
    public static PadctlJson Readable { get; } = new(new JsonSerializerOptions
    {
        // same rules as the attribute above, a context built from options ignores it
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}