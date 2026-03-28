using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxCategories;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.TaxCategory)]
public class DeleteTaxCategoryCommand : IRequest<Unit>
{
    public Guid Id { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeleteTaxCategoryCommandHandler : IRequestHandler<DeleteTaxCategoryCommand, Unit>
{
    private readonly ITaxCategoryRepository _repository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public DeleteTaxCategoryCommandHandler(
        ITaxCategoryRepository repository,
        IAuditService auditService,
        ILoggerManager logger,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _auditService = auditService;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<Unit> Handle(DeleteTaxCategoryCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "DeleteTaxCategory: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var taxCategory = await _repository.GetByIdAsync(request.Id);

        if (taxCategory == null)
        {
            throw new DomainException(
                userMessage: "Tax category not found",
                logMessage: $"DeleteTaxCategory failed: Category {request.Id} not found",
                errorCode: ErrorCodes.TaxCategoryNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (await _repository.HasAssociatedClassesAsync(request.Id))
        {
            throw new DomainException(
                userMessage: $"Cannot delete tax category '{taxCategory.CategoryName}' because it has associated pricing classes. Please delete all related classes first",
                logMessage: $"DeleteTaxCategory failed: Category {request.Id} has associated FMTClasses",
                errorCode: ErrorCodes.TaxCategoryHasClasses,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var categoryName = taxCategory.CategoryName;

        await _repository.DeleteAsync(taxCategory);

        _logger.LogWarning("Tax category deleted: {CategoryName} by user {UserId}", categoryName, userId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TAX_CATEGORY_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
