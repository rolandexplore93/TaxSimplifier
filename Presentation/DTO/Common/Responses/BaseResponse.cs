namespace Presentation.DTO.Common;

public class BaseResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public IEnumerable<string>? Errors { get; set; }
    public string? ErrorCode { get; set; }

    public BaseResponse(bool success, string? message, T? data, IEnumerable<string>? errors = null, string? errorCode = null)
    {
        Success = success;
        Message = message;
        Data = data;
        Errors = errors;
        ErrorCode = errorCode;
    }
}
