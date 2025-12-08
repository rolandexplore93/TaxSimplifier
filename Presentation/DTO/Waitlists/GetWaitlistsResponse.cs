using Application.Queries.Waitlists;

namespace Presentation.DTO.Waitlists;

public class GetWaitlistsResponse
{
    public List<WaitlistResponse> Waitlists { get; set; } = new();
    public PaginationMetadata Pagination { get; set; }
}

public class PaginationMetadata
{
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }

    public static PaginationMetadata FromQueryResult(GetWaitlistsResult result)
    {
        return new PaginationMetadata
        {
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            TotalPages = result.TotalPages,
            HasPreviousPage = result.HasPreviousPage,
            HasNextPage = result.HasNextPage
         };
    }
}
