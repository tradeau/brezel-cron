namespace Brezel.Web;

public record LogTail(string File, string[] Lines);

public record ApiError(string Error);
