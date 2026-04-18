using Domain.Enums;

namespace Application.Interfaces;

public interface IBookkeepingEntitlementService
{
    Task ValidateAsync(Guid subscriptionId, Guid taxFilingCaseId, BookkeepingType type);
}
