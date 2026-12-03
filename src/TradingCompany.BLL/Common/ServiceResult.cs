namespace TradingCompany.BLL.Common;

public class ServiceResult
{
    public bool IsSuccess { get; }

    public string? ErrorMessage { get; }

    protected ServiceResult(bool isSuccess, string? errorMessage)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    public static ServiceResult Success() => new(true, null);

    public static ServiceResult Failure(string errorMessage) =>
        new(false, string.IsNullOrWhiteSpace(errorMessage) ? "Сталася помилка виконання операції." : errorMessage);
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Value { get; }

    private ServiceResult(bool isSuccess, T? value, string? errorMessage)
        : base(isSuccess, errorMessage)
    {
        Value = value;
    }

    public static ServiceResult<T> Success(T value) => new(true, value, null);

    public new static ServiceResult<T> Failure(string errorMessage) =>
        new(false, default, string.IsNullOrWhiteSpace(errorMessage) ? "Сталася помилка виконання операції." : errorMessage);
}
