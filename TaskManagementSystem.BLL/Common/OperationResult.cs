namespace TaskManagementSystem.BLL.Common;

public class OperationResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }

    public static OperationResult Ok() => new() { Success = true };
    public static OperationResult Fail(string error) => new() { Success = false, Error = error };
}

public class OperationResult<T> : OperationResult
{
    public T? Value { get; set; }

    public static OperationResult<T> Ok(T value) => new() { Success = true, Value = value };
    public new static OperationResult<T> Fail(string error) => new() { Success = false, Error = error };
}
