namespace TaskManagementSystem.BLL.DTOs;

// Standard return type for service methods that can fail with a message the user should see.
// Everyone on the team can reuse it.
public class ServiceResult
{
    public bool Succeeded { get; init; }
    public string? Error { get; init; }

    // Name of the form field the error belongs to (optional), e.g. "Name"
    public string? ErrorField { get; init; }

    public static ServiceResult Ok() => new() { Succeeded = true };

    public static ServiceResult Fail(string error, string? field = null)
        => new() { Error = error, ErrorField = field };

    // The same two results under the names the planning and automation services use
    public static ServiceResult Success() => Ok();

    public static ServiceResult Failure(string error, string? field = null) => Fail(error, field);
}

public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; init; }

    public static ServiceResult<T> Ok(T value) => new() { Succeeded = true, Value = value };

    public new static ServiceResult<T> Fail(string error, string? field = null)
        => new() { Error = error, ErrorField = field };

    public static ServiceResult<T> Success(T value) => Ok(value);

    public new static ServiceResult<T> Failure(string error, string? field = null) => Fail(error, field);
}
