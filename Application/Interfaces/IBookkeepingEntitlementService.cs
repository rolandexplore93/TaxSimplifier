using Domain.Enums;

namespace Application.Interfaces;

public interface IBookkeepingEntitlementService
{
    /// <summary>
    /// Validates the user's entitlement to create bookkeeping records.
    /// For free trial: Manual and AI-Assisted share the same BookkeepingUpload limit.
    /// For paid plans: Manual is unlimited; AI-Assisted has a separate AIAssistedBookkeepingUpload limit.
    /// </summary>
    Task ValidateAsync(Guid subscriptionId, Guid taxFilingCaseId, BookkeepingType type, EntryMethod entryMethod);
}
