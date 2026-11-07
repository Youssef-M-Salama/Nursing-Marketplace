using System.Net;

namespace NursingMarketplace.Business.Common;

public sealed class BusinessException : Exception
{
    public BusinessException(
        string code,
        string message,
        int statusCode = (int)HttpStatusCode.BadRequest,
        IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        Errors = errors;
    }

    public string Code { get; }

    public int StatusCode { get; }

    public IDictionary<string, string[]>? Errors { get; }

    public static BusinessException NotFound(string code, string message)
        => new(code, message, (int)HttpStatusCode.NotFound);

    public static BusinessException Conflict(string code, string message)
        => new(code, message, (int)HttpStatusCode.Conflict);

    public static BusinessException Unauthorized(string code, string message)
        => new(code, message, (int)HttpStatusCode.Unauthorized);

    public static BusinessException Forbidden(string code, string message)
        => new(code, message, (int)HttpStatusCode.Forbidden);

    public static BusinessException TooManyRequests(string code, string message)
        => new(code, message, (int)HttpStatusCode.TooManyRequests);

    public static BusinessException Validation(
        IDictionary<string, string[]> errors,
        string message = "One or more validation errors occurred.")
        => new("VALIDATION_ERROR", message, (int)HttpStatusCode.BadRequest, errors);
}
