using System.Text.Json.Serialization;
using Brezel.Running;

namespace Brezel;

[JsonSerializable(typeof(RunResult))]
[JsonSerializable(typeof(RunResult[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class BrezelJsonContext : JsonSerializerContext
{
}
