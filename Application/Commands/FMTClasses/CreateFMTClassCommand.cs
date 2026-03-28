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

namespace Application.Commands.FMTClasses;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.FMTClass)]
public class CreateFMTClassCommand : IRequest<CreateFMTClassResult>
{
    [Required]
    public Guid TaxCategoryId { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    public string ClassName { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    public string PlanName { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal GrossIncomeFrom { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal GrossIncomeTo { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal CostForFourInstallment { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal CostForPayOnce { get; set; }

    [Required]
    public TaxReturnsPackageKey TaxReturnsPackageKey { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreateFMTClassResult
{
    public Guid Id { get; set; }
    public Guid TaxCategoryId { get; set; }
    public string TaxCategoryName { get; set; }
    public string ClassName { get; set; }
    public string PlanName { get; set; }
    public string? Description { get; set; }
    public decimal GrossIncomeFrom { get; set; }
    public decimal GrossIncomeTo { get; set; }
    public decimal CostForFourInstallment { get; set; }
    public decimal CostForPayOnce { get; set; }
    public TaxReturnsPackageKey TaxReturnsPackageKey { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateFMTClassCommandValidator : AbstractValidator<CreateFMTClassCommand>
{
    private readonly ITaxCategoryRepository _taxCategoryRepository;
    private readonly IFMTClassRepository _fmtClassRepository;

    public CreateFMTClassCommandValidator(
        ITaxCategoryRepository taxCategoryRepository,
        IFMTClassRepository fmtClassRepository)
    {
        _taxCategoryRepository = taxCategoryRepository;
        _fmtClassRepository = fmtClassRepository;

        RuleFor(x => x.TaxCategoryId)
            .NotEmpty().WithMessage("Tax category is required")
            .MustAsync(TaxCategoryExists).WithMessage("Tax category does not exist");

        RuleFor(x => x.ClassName)
            .NotEmpty().WithMessage("Class name is required")
            .MinimumLength(2).WithMessage("Class name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Class name cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Class name can only contain letters, numbers, spaces, hyphens, and parentheses");

        RuleFor(x => x.PlanName)
            .NotEmpty().WithMessage("Plan name is required")
            .MinimumLength(2).WithMessage("Plan name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Plan name cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Plan name can only contain letters, numbers, spaces, hyphens, and parentheses");

        RuleFor(x => x.Description)
            .MaximumLength(200).WithMessage("Description cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        RuleFor(x => x.GrossIncomeFrom)
            .GreaterThanOrEqualTo(0).WithMessage("Gross income from must be greater than or equal to 0");

        RuleFor(x => x.GrossIncomeTo)
            .GreaterThan(x => x.GrossIncomeFrom)
            .WithMessage("Gross income to must be greater than gross income from");

        RuleFor(x => x.CostForPayOnce)
            .GreaterThanOrEqualTo(0).WithMessage("Cost for pay once must be greater than or equal to 0");

        RuleFor(x => x.CostForFourInstallment)
            .GreaterThanOrEqualTo(x => x.CostForPayOnce)
            .WithMessage("Cost for four installments must be greater than or equal to cost for pay once");

        RuleFor(x => x.TaxReturnsPackageKey)
            .IsInEnum().WithMessage("Invalid tax returns package key")
            .MustAsync(async (key, cancellation) =>
            !await _fmtClassRepository.PackageKeyExistsAsync(key))
            .WithMessage("This package key is already in use");

        RuleFor(x => x)
            .MustAsync(NotHaveOverlappingIncomeRange)
            .WithMessage("Income range overlaps with an existing class in this category");
    }

    private async Task<bool> TaxCategoryExists(Guid taxCategoryId, CancellationToken cancellationToken)
    {
        return await _taxCategoryRepository.ExistsAsync(taxCategoryId, cancellationToken);
    }

    private async Task<bool> NotHaveOverlappingIncomeRange(CreateFMTClassCommand command, CancellationToken cancellationToken)
    {
        var existingClasses = await _fmtClassRepository.GetByTaxCategoryIdAsync(command.TaxCategoryId);

        return !existingClasses.Any(c =>
            (command.GrossIncomeFrom >= c.GrossIncomeFrom && command.GrossIncomeFrom <= c.GrossIncomeTo) ||
               (command.GrossIncomeTo >= c.GrossIncomeFrom && command.GrossIncomeTo <= c.GrossIncomeTo) ||
       (command.GrossIncomeFrom <= c.GrossIncomeFrom && command.GrossIncomeTo >= c.GrossIncomeTo));
    }
}

public class CreateFMTClassCommandHandler : IRequestHandler<CreateFMTClassCommand, CreateFMTClassResult>
{
    private readonly IFMTClassRepository _repository;
    private readonly ITaxCategoryRepository _taxCategoryRepository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public CreateFMTClassCommandHandler(
        IFMTClassRepository repository,
        ITaxCategoryRepository taxCategoryRepository,
        IAuditService auditService,
        ILoggerManager logger,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _taxCategoryRepository = taxCategoryRepository;
        _auditService = auditService;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<CreateFMTClassResult> Handle(CreateFMTClassCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "CreateFMTClass: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var taxCategory = await _taxCategoryRepository.GetByIdAsync(request.TaxCategoryId);

        if (taxCategory == null)
        {
            throw new DomainException(
                userMessage: "Tax category not found",
                logMessage: $"CreateFMTClass failed: Tax category {request.TaxCategoryId} not found",
                errorCode: ErrorCodes.TaxCategoryNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var fmtClass = new FMTClass
        {
            Id = UUID.CreateVersion7(),
            TaxCategoryId = request.TaxCategoryId,
            TaxCategoryName = taxCategory.CategoryName,
            TaxCategoryDescription = taxCategory.Description,
            ClassName = request.ClassName.Trim(),
            PlanName = request.PlanName.Trim(),
            Description = request.Description?.Trim(),
            GrossIncomeFrom = request.GrossIncomeFrom,
            GrossIncomeTo = request.GrossIncomeTo,
            CostForFourInstallment = request.CostForFourInstallment,
            CostForPayOnce = request.CostForPayOnce,
            TaxReturnsPackageKey = request.TaxReturnsPackageKey,
            CreatedAt = DateTime.UtcNow,
            AddedBy = userId
        };

        await _repository.CreateAsync(fmtClass);

        _logger.LogInfo("FMT Class created: {ClassName} ({PlanName}) in category {CategoryName} by user {UserId}",
            fmtClass.ClassName, fmtClass.PlanName, taxCategory.CategoryName, userId);

        var auditPayload = new
        {
            request.TaxCategoryId,
            request.ClassName,
            request.PlanName,
            request.Description,
            request.GrossIncomeFrom,
            request.GrossIncomeTo,
            request.CostForFourInstallment,
            request.CostForPayOnce,
            request.TaxReturnsPackageKey
        };

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FMT_CLASS_CREATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new CreateFMTClassResult
        {
            Id = fmtClass.Id,
            TaxCategoryId = fmtClass.TaxCategoryId,
            TaxCategoryName = fmtClass.TaxCategoryName,
            ClassName = fmtClass.ClassName,
            PlanName = fmtClass.PlanName,
            Description = fmtClass.Description,
            GrossIncomeFrom = fmtClass.GrossIncomeFrom,
            GrossIncomeTo = fmtClass.GrossIncomeTo,
            CostForFourInstallment = fmtClass.CostForFourInstallment,
            CostForPayOnce = fmtClass.CostForPayOnce,
            TaxReturnsPackageKey = fmtClass.TaxReturnsPackageKey,
            CreatedAt = fmtClass.CreatedAt
        };
    }
}
