namespace NursingMarketplace.Business.Common;

public sealed class ValidationCollector
{
    private readonly Dictionary<string, List<string>> _errors =
        new(StringComparer.OrdinalIgnoreCase);

    public bool HasErrors => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        if (!messages.Contains(message, StringComparer.Ordinal))
        {
            messages.Add(message);
        }
    }

    public Dictionary<string, string[]> ToDictionary()
        => _errors.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);

    public void ThrowIfAny()
    {
        if (!HasErrors)
        {
            return;
        }

        throw new BusinessException(
            "VALIDATION_ERROR",
            "One or more validation errors occurred.",
            400,
            ToDictionary());
    }
}
