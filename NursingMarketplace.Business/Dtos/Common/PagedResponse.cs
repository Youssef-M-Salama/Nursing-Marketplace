namespace NursingMarketplace.Business.Dtos.Common;

/// <summary>
/// Standard paginated list envelope used by every list endpoint.
/// </summary>
/// <typeparam name="T">Type of the items in the page.</typeparam>
public sealed class PagedResponse<T>
{
    /// <summary>
    /// Items in the requested page.
    /// </summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>
    /// One-based page number.
    /// </summary>
    /// <example>1</example>
    public int Page { get; init; }

    /// <summary>
    /// Number of items requested per page. Never greater than 50.
    /// </summary>
    /// <example>20</example>
    public int PageSize { get; init; }

    /// <summary>
    /// Total number of matching items across all pages.
    /// </summary>
    /// <example>42</example>
    public int Total { get; init; }
}
