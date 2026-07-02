using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Response;

public sealed class ApiResponse<T>
{
    public bool Success { get; set; }

    public int StatusCode { get; set; }

    public string Message { get; set; } = string.Empty;

    public T? Data { get; set; }

    public string? CorrelationId { get; set; }

    public string Timestamp { get; set; } =
        DateTime.UtcNow.ToString("o");

    public List<string>? Errors { get; set; }

    public ApiResponse(
        bool success,
        int statusCode,
        string message,
        T? data = default,
        string? correlationId = null,
        List<string>? errors = null)
    {
        Success = success;
        StatusCode = statusCode;
        Message = message;
        Data = data;
        CorrelationId = correlationId;
        Errors = errors;
    }
}


/// <summary>
/// Standard API response wrapper ensuring consistent structure across all endpoints.
/// </summary>
//public sealed class ApiResponse<T>
//{
//    public bool Success { get; set; }
//    public string Message { get; set; } = string.Empty;
//    public T? Data { get; set; }
//    public string? CorrelationId { get; set; }
//    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

//    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
//    public List<string>? Errors { get; set; }

//    public static ApiResponse<T> SuccessResponse(T data, string message, string? correlationId = null)
//    {
//        return new ApiResponse<T>
//        {
//            Success = true,
//            Message = message,
//            Data = data,
//            CorrelationId = correlationId
//        };
//    }

//    public static ApiResponse<T> FailureResponse(string message, List<string>? errors = null, string? correlationId = null)
//    {
//        return new ApiResponse<T>
//        {
//            Success = false,
//            Message = message,
//            Errors = errors,
//            CorrelationId = correlationId
//        };
//    }

//}
