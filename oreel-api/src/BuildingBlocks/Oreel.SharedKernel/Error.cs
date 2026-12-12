namespace Oreel.SharedKernel;

/// <summary>How a failure should be treated by callers (e.g. mapped to an HTTP status).</summary>
public enum ErrorKind
{
    None,
    Validation,
    NotFound,
    Conflict,
}

/// <summary>A domain or application failure with a stable, machine-readable code.</summary>
public sealed record Error(string Code, string Message, ErrorKind Kind)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorKind.None);

    public static Error Validation(string code, string message) => new(code, message, ErrorKind.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorKind.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorKind.Conflict);
}
