namespace NursingMarketplace.Api.Swagger;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ProblemResponseExampleAttribute(int statusCode, string code, string title)
    : Attribute
{
    public int StatusCode { get; } = statusCode;

    public string Code { get; } = code;

    public string Title { get; } = title;

    public string? Detail { get; set; }

    public string[] Fields { get; set; } = [];
}
