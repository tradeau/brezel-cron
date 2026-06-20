using System.Text.Json.Serialization;
using Brezel.Running;
using Brezel.Web;

namespace Brezel;

[JsonSerializable(typeof(RunResult))]
[JsonSerializable(typeof(RunResult[]))]
[JsonSerializable(typeof(RunRecord))]
[JsonSerializable(typeof(RunRecord[]))]
[JsonSerializable(typeof(JobStatus))]
[JsonSerializable(typeof(JobStatus[]))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class BrezelJsonContext : JsonSerializerContext
{
}
