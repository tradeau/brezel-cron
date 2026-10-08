namespace Brezel.Web;

/// <summary>Last lines of the newest log of a job.</summary>
public record LogTail(string File, string[] Lines);

/// <summary>Body of the error answers.</summary>
public record ApiError(string Error);
