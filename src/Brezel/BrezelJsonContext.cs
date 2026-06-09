using System.Text.Json.Serialization;
using Brezel.Running;

namespace Brezel;

[JsonSerializable(typeof(RunResult))]
[JsonSerializable(typeof(RunResult[]))]
[JsonSerializable(typeof(RunRecord))]
[JsonSerializable(typeof(RunRecord[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class BrezelJsonContext : JsonSerializerContext
{
}
