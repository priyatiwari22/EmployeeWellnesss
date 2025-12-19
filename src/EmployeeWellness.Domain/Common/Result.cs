namespace EmployeeWellness.Domain.Common;

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public List<string> Errors { get; }
    public string ErrorMessage => string.Join(", ", Errors);

    protected Result(bool isSuccess, List<string>? errors = null)
    {
        IsSuccess = isSuccess;
        Errors = errors ?? new List<string>();
    }

    public static Result Success() => new(true);
    public static Result Failure(string error) => new(false, new List<string> { error });
    public static Result Failure(List<string> errors) => new(false, errors);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(string error) => new(default, false, new List<string> { error });
    public static Result<T> Failure<T>(List<string> errors) => new(default, false, errors);
}

public class Result<T> : Result
{
    public T? Value { get; }

    internal Result(T? value, bool isSuccess, List<string>? errors = null)
        : base(isSuccess, errors)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new(value, true, null);
    public new static Result<T> Failure(string error) => new(default, false, new List<string> { error });
    public new static Result<T> Failure(List<string> errors) => new(default, false, errors);
}
