namespace Application.Common.Pagination;

/// <summary>
/// Generic reusable pagination wrapper. Use this as the return shape
/// for any query that returns a paginated list of items.
/// </summary>
public class PagedResult<T>
{
    public List<T> Records { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;

    public static PagedResult<T> Create(IEnumerable<T> records, int totalCount, int page, int pageSize) =>
        new()
        {
            Records = records.ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
}
