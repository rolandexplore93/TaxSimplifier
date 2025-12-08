using Application.Common.Mappings;
using Application.Queries.Waitlists;
using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Waitlists;

public class GetWaitlistsRequest : IMapFrom<GetWaitlistsQuery>
{
    /// <summary>
    /// Filter waitlists by email (partial match)
    /// </summary>
    public string? EmailFilter { get; set; }

    /// <summary>
    /// Filter waitlists created from this date
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter waitlists created up to this date
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Page number (default: 1)
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Page size (default: 100, max: 1000)
    /// </summary>
    [Range(1, 1000, ErrorMessage = "Page size must be between 1 and 1000")]
    public int PageSize { get; set; } = 100;
}
