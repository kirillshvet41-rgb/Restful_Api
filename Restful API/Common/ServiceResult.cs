namespace Restful_API.Common
{
    public enum ErrorType
    {
        None,
        Validation,
        NotFound,
        Conflict
    }

    public class ServiceResult<T>
    {
        public bool IsSuccess { get; private set; }
        public T? Data { get; private set; }
        public string? ErrorMessage { get; private set; }
        public ErrorType ErrorType { get; private set; }

        public static ServiceResult<T> Success(T data) => new()
        {
            IsSuccess = true,
            Data = data,
            ErrorType = ErrorType.None
        };

        public static ServiceResult<T> Failure(ErrorType errorType, string message) => new()
        {
            IsSuccess = false,
            ErrorType = errorType,
            ErrorMessage = message
        };
    }
}