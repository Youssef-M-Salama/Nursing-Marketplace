namespace NursingMarketplace.Api.Middleware;

public static class ProblemResponseStatus
{
    public static (string Code, string Title) For(int statusCode)
        => statusCode switch
        {
            StatusCodes.Status400BadRequest =>
                ("BAD_REQUEST", "The request is invalid."),
            StatusCodes.Status401Unauthorized =>
                ("UNAUTHORIZED", "Unauthorized"),
            StatusCodes.Status403Forbidden =>
                ("FORBIDDEN", "Forbidden"),
            StatusCodes.Status404NotFound =>
                ("NOT_FOUND", "The requested resource was not found."),
            StatusCodes.Status405MethodNotAllowed =>
                ("METHOD_NOT_ALLOWED", "The HTTP method is not allowed for this resource."),
            StatusCodes.Status406NotAcceptable =>
                ("NOT_ACCEPTABLE", "The requested response format is not supported."),
            StatusCodes.Status408RequestTimeout =>
                ("REQUEST_TIMEOUT", "The request timed out."),
            StatusCodes.Status413PayloadTooLarge =>
                ("PAYLOAD_TOO_LARGE", "The request payload is too large."),
            StatusCodes.Status415UnsupportedMediaType =>
                ("UNSUPPORTED_MEDIA_TYPE", "The request content type is not supported."),
            StatusCodes.Status429TooManyRequests =>
                ("RATE_LIMITED", "Too many requests."),
            StatusCodes.Status500InternalServerError =>
                ("INTERNAL_ERROR", "An unexpected error occurred."),
            StatusCodes.Status503ServiceUnavailable =>
                ("SERVICE_UNAVAILABLE", "The service is temporarily unavailable."),
            _ => ("HTTP_ERROR", "The request failed.")
        };
}
