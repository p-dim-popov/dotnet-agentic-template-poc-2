namespace Platform.Kernel;

public enum ErrorKind
{
    NotFound,
    Conflict,
    Rule,
    Forbidden,
}

/// <summary>An expected failure. The code has the form <c>module.snake_case_error</c>.</summary>
public sealed record Error(string Code, string Message, ErrorKind Kind)
{
    public static Error NotFound(string code, string message) => new(code, message, ErrorKind.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorKind.Conflict);

    public static Error Rule(string code, string message) => new(code, message, ErrorKind.Rule);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorKind.Forbidden);
}
