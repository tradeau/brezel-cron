using System.Text.Json.Serialization;
using Brezel.Notify;
using Brezel.Running;
using Brezel.Web;

namespace Brezel;

[JsonSerializable(typeof(RunResult))]
[JsonSerializable(typeof(RunResult[]))]
[JsonSerializable(typeof(RunRecord))]
[JsonSerializable(typeof(RunRecord[]))]
[JsonSerializable(typeof(JobStatus))]
[JsonSerializable(typeof(JobStatus[]))]
[JsonSerializable(typeof(LogTail))]
[JsonSerializable(typeof(ApiError))]
[JsonSerializable(typeof(GotifyMessage))]
[JsonSerializable(typeof(WebhookPayload))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
internal partial class BrezelJsonContext : JsonSerializerContext
{
}
