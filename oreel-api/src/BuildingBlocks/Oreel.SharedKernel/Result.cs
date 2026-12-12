namespace Oreel.SharedKernel;

/// <summary>Outcome of an operation that returns no value.</summary>
public class Result
{
    protected Result(Error error) => Error = error;

    public Error Error { get; }
    public bool IsSuccess => Error == Error.None;
    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(Error.None);

    public static Result Failure(Error error) =>
        error == Error.None ? throw new ArgumentException("A failure needs an error.", nameof(error)) : new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Outcome of an operation that returns a value on success.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(Error.None) => _value = value;

    private Result(Error error) : base(error) { }

    /// <summary>The value; throws when the result is a failure.</summary>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Failed result has no value: {Error.Code}");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(Error error) =>
        error == Error.None ? throw new ArgumentException("A failure needs an error.", nameof(error)) : new(error);

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
