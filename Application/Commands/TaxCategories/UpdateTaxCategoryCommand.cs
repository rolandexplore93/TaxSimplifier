using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxCategories;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxCategory)]
public class UpdateTaxCategoryCommand : IRequest<UpdateTaxCategoryResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [MaxLength(100)]
    public string? CategoryName { get; set; }

    [MaxLength(255)]
    public string? Description { get; set; }
}

public class UpdateTaxCategoryResult
{
    public Guid Id { get; set; }
    public string CategoryName { get; set; }
    public string? Description { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpdateTaxCategoryCommandValidator : AbstractValidator<UpdateTaxCategoryCommand>
{
    public UpdateTaxCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Tax category ID is required");

        RuleFor(x => x.CategoryName)
            .MinimumLength(2).WithMessage("Category name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Category name can only contain letters, numbers, spaces, hyphens, and parentheses")
            .When(x => !string.IsNullOrWhiteSpace(x.CategoryName));

        RuleFor(x => x.Description)
            .MaximumLength(255).WithMessage("Description cannot exceed 255 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.CategoryName) || x.Description != null)
            .WithMessage("At least one field must be provided for update");
    }
}

public class UpdateTaxCategoryCommandHandler : IRequestHandler<UpdateTaxCategoryCommand, UpdateTaxCategoryResult>
{
    private readonly ITaxCategoryRepository _repository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public UpdateTaxCategoryCommandHandler(
        ITaxCategoryRepository repository,
        IFMTClassRepository fmtClassRepository,
        IAuditService auditService,
        ILoggerManager logger,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _fmtClassRepository = fmtClassRepository;
        _auditService = auditService;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<UpdateTaxCategoryResult> Handle(UpdateTaxCategoryCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateTaxCategory: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxCategory = await _repository.GetByIdAsync(request.Id);

        if (taxCategory == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxCategoryNotFound,
                logMessage: $"UpdateTaxCategory failed: Category {request.Id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var oldName = taxCategory.CategoryName;
        var nameChanged = false;

        if (!string.IsNullOrWhiteSpace(request.CategoryName))
        {
            // Check if new name conflicts with existing category (excluding current one)
            if (await _repository.CategoryNameExistsAsync(request.CategoryName, request.Id))
            {
                throw new DomainException(
                    userMessage: $"Another tax category with the name '{request.CategoryName}' already exists",
                    logMessage: $"UpdateTaxCategory failed: Duplicate name '{request.CategoryName}' for category {request.Id}",
                    errorCode: ErrorCodes.ResourceAlreadyExists,
                    statusCode: StatusCodes.BadRequest);
            }

            taxCategory.CategoryName = request.CategoryName.Trim();
            nameChanged = true;
        }

        if (request.Description != null) taxCategory.Description = request.Description.Trim();

        taxCategory.UpdatedAt = DateTime.UtcNow;
        taxCategory.LastUpdatedBy = userId;

        await _repository.UpdateAsync(taxCategory);

        // Update denormalized fields in related FMTClasses only when relevant fields changed
        if (nameChanged || request.Description != null)
        {
            await _fmtClassRepository.UpdateDenormalizedCategoryFieldsAsync(
                taxCategory.Id,
                taxCategory.CategoryName,
                taxCategory.Description);
        }

        _logger.LogInfo("Tax category updated: {OldName} -> {NewName} by user {UserId}",
            oldName, taxCategory.CategoryName, userId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TAX_CATEGORY_UPDATED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new UpdateTaxCategoryResult
        {
            Id = taxCategory.Id,
            CategoryName = taxCategory.CategoryName,
            Description = taxCategory.Description,
            UpdatedAt = taxCategory.UpdatedAt.Value
        };
    }
}
