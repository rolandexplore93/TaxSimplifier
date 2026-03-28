using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxCategories;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TaxCategory)]
public class CreateTaxCategoryCommand : IRequest<CreateTaxCategoryResult>
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string CategoryName { get; set; }

    [MaxLength(255)]
    public string? Description { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreateTaxCategoryResult
{
    public Guid Id { get; set; }
    public string CategoryName { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateTaxCategoryCommandValidator : AbstractValidator<CreateTaxCategoryCommand>
{
    public CreateTaxCategoryCommandValidator()
    {
        RuleFor(x => x.CategoryName)
            .NotEmpty().WithMessage("Category name is required")
            .MinimumLength(2).WithMessage("Category name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Category name can only contain letters, numbers, spaces, hyphens, and parentheses");

        RuleFor(x => x.Description)
            .MaximumLength(255).WithMessage("Description cannot exceed 255 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}

public class CreateTaxCategoryCommandHandler : IRequestHandler<CreateTaxCategoryCommand, CreateTaxCategoryResult>
{
    private readonly ITaxCategoryRepository _repository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public CreateTaxCategoryCommandHandler(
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

    public async Task<CreateTaxCategoryResult> Handle(CreateTaxCategoryCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "CreateTaxCategory: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        if (await _repository.CategoryNameExistsAsync(request.CategoryName))
        {
            throw new DomainException(
                userMessage: $"A tax category with the name '{request.CategoryName}' already exists",
                logMessage: $"CreateTaxCategory failed: Duplicate category name '{request.CategoryName}'",
                errorCode: ErrorCodes.TaxCategoryNameExists,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var taxCategory = new TaxCategory
        {
            Id = UUID.CreateVersion7(),
            CategoryName = request.CategoryName.Trim(),
            Description = request.Description?.Trim(),
            CreatedAt = DateTime.UtcNow,
            AddedBy = userId
        };

        await _repository.CreateAsync(taxCategory);

        _logger.LogInfo("Tax category created: {CategoryName} by user {UserId}", taxCategory.CategoryName, userId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TAX_CATEGORY_CREATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new CreateTaxCategoryResult
        {
            Id = taxCategory.Id,
            CategoryName = taxCategory.CategoryName,
            Description = taxCategory.Description,
            CreatedAt = taxCategory.CreatedAt
        };
    }
}
