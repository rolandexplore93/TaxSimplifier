namespace Application.Common.Pagination;

/// <summary>
/// Marker interface for any paginated CQRS request.
/// Implementing classes must provide default values for Page and PageSize
/// (interfaces cannot carry default property values in C#).
/// Convention: Page = 1, PageSize = 50.
/// </summary>
public interface IPaginatedRequest
{
    int Page { get; }
    int PageSize { get; }
}
