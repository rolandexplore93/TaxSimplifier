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

namespace Application.Commands.FMTClasses;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.FMTClass)]
public class UpdateFMTClassCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [MaxLength(50)]
    public string? ClassName { get; set; }

    [MaxLength(50)]
    public string? PlanName { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    public decimal? GrossIncomeFrom { get; set; }

    public decimal? GrossIncomeTo { get; set; }

    public decimal? CostForFourInstallment { get; set; }

    public decimal? CostForPayOnce { get; set; }

    public TaxReturnsPackageKey? TaxReturnsPackageKey { get; set; }
}

public class UpdateFMTClassCommandValidator : AbstractValidator<UpdateFMTClassCommand>
{
    private readonly IFMTClassRepository _fmtClassRepository;

    public UpdateFMTClassCommandValidator(IFMTClassRepository fmtClassRepository)
    {
        _fmtClassRepository = fmtClassRepository;

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("FMT Class ID is required");

        RuleFor(x => x.ClassName)
            .MinimumLength(2).WithMessage("Class name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Class name cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Class name can only contain letters, numbers, spaces, hyphens, and parentheses")
            .When(x => !string.IsNullOrWhiteSpace(x.ClassName));

        RuleFor(x => x.PlanName)
            .MinimumLength(2).WithMessage("Plan name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Plan name cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9\s\-()]+$")
            .WithMessage("Plan name can only contain letters, numbers, spaces, hyphens, and parentheses")
            .When(x => !string.IsNullOrWhiteSpace(x.PlanName));

        RuleFor(x => x.Description)
            .MaximumLength(200).WithMessage("Description cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        RuleFor(x => x.GrossIncomeFrom)
            .GreaterThanOrEqualTo(0).WithMessage("Gross income from must be greater than or equal to 0")
            .When(x => x.GrossIncomeFrom.HasValue);

        RuleFor(x => x.GrossIncomeTo)
            .GreaterThanOrEqualTo(0).WithMessage("Gross income to must be greater than or equal to 0")
            .When(x => x.GrossIncomeTo.HasValue);

        RuleFor(x => x.CostForPayOnce)
            .GreaterThanOrEqualTo(0).WithMessage("Cost for pay once must be greater than or equal to 0")
            .When(x => x.CostForPayOnce.HasValue);

        RuleFor(x => x.CostForFourInstallment)
            .GreaterThanOrEqualTo(0).WithMessage("Cost for four installments must be greater than or equal to 0")
            .When(x => x.CostForFourInstallment.HasValue);

        RuleFor(x => x.TaxReturnsPackageKey)
            .IsInEnum().WithMessage("Invalid tax returns package key")
            .MustAsync(async (command, key, cancellation) =>
            !await _fmtClassRepository.PackageKeyExistsAsync(key!.Value, command.Id))
            .WithMessage("This package key is already in use by another class")
            .When(x => x.TaxReturnsPackageKey.HasValue);

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ClassName) ||
                !string.IsNullOrWhiteSpace(x.PlanName) ||
                x.Description != null ||
                x.GrossIncomeFrom.HasValue ||
                x.GrossIncomeTo.HasValue ||
                x.CostForFourInstallment.HasValue ||
                x.CostForPayOnce.HasValue ||
                x.TaxReturnsPackageKey.HasValue)
            .WithMessage("At least one field must be provided for update");

        RuleFor(x => x)
            .MustAsync(NotHaveOverlappingIncomeRange)
            .WithMessage("Income range overlaps with an existing class in this category")
            .When(x => x.GrossIncomeFrom.HasValue || x.GrossIncomeTo.HasValue);
    }

    private async Task<bool> NotHaveOverlappingIncomeRange(
        UpdateFMTClassCommand command,
        CancellationToken cancellationToken)
    {
        var currentClass = await _fmtClassRepository.GetByIdAsync(command.Id);
        if (currentClass == null)
            return true;

        // Use effective values (new if provided, else existing)
        var incomeFrom = command.GrossIncomeFrom ?? currentClass.GrossIncomeFrom;
        var incomeTo = command.GrossIncomeTo ?? currentClass.GrossIncomeTo;

        if (incomeTo <= incomeFrom)
            return false;

        var existingClasses = await _fmtClassRepository.GetByTaxCategoryIdAsync(currentClass.TaxCategoryId);

        return !existingClasses.Where(c => c.Id != command.Id).Any(c =>
                (incomeFrom >= c.GrossIncomeFrom && incomeFrom <= c.GrossIncomeTo) ||
                (incomeTo >= c.GrossIncomeFrom && incomeTo <= c.GrossIncomeTo) ||
                (incomeFrom <= c.GrossIncomeFrom && incomeTo >= c.GrossIncomeTo));
    }
}

public class UpdateFMTClassCommandHandler : IRequestHandler<UpdateFMTClassCommand, Unit>
{
    private readonly IFMTClassRepository _repository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public UpdateFMTClassCommandHandler(
        IFMTClassRepository repository,
        IAuditService auditService,
        ILoggerManager logger,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _auditService = auditService;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<Unit> Handle(UpdateFMTClassCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateFMTClass: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var fmtClass = await _repository.GetByIdAsync(request.Id);

        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: UserMessages.FMTClassNotFound,
                logMessage: $"UpdateFMTClass failed: Class {request.Id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var oldClassName = fmtClass.ClassName;
        var oldPlanName = fmtClass.PlanName;

        if (!string.IsNullOrWhiteSpace(request.ClassName)) fmtClass.ClassName = request.ClassName.Trim();
        if (!string.IsNullOrWhiteSpace(request.PlanName)) fmtClass.PlanName = request.PlanName.Trim();
        if (request.Description != null) fmtClass.Description = request.Description.Trim();
        if (request.GrossIncomeFrom.HasValue) fmtClass.GrossIncomeFrom = request.GrossIncomeFrom.Value;
        if (request.GrossIncomeTo.HasValue) fmtClass.GrossIncomeTo = request.GrossIncomeTo.Value;
        if (request.CostForFourInstallment.HasValue) fmtClass.CostForFourInstallment = request.CostForFourInstallment.Value;
        if (request.CostForPayOnce.HasValue) fmtClass.CostForPayOnce = request.CostForPayOnce.Value;
        if (request.TaxReturnsPackageKey.HasValue) fmtClass.TaxReturnsPackageKey = request.TaxReturnsPackageKey.Value;

        // Validate cross-field rules with effective values
        if (fmtClass.GrossIncomeTo <= fmtClass.GrossIncomeFrom)
        {
            throw new DomainException(
                userMessage: "Gross income to must be greater than gross income from",
                logMessage: $"UpdateFMTClass failed: Invalid income range for class {request.Id}",
                errorCode: ErrorCodes.ValidationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        if (fmtClass.CostForFourInstallment < fmtClass.CostForPayOnce)
        {
            throw new DomainException(
                userMessage: "Cost for four installments must be greater than or equal to cost for pay once",
                logMessage: $"UpdateFMTClass failed: Invalid cost relationship for class {request.Id}",
                errorCode: ErrorCodes.ValidationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        fmtClass.UpdatedAt = DateTime.UtcNow;
        fmtClass.LastUpdatedBy = userId;

        await _repository.UpdateAsync(fmtClass);

        _logger.LogInfo("FMT Class updated: {OldClassName} -> {NewClassName} ({PlanName}) by user {UserId}",
            oldClassName, fmtClass.ClassName, fmtClass.PlanName, userId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FMT_CLASS_UPDATED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return Unit.Value;
    }
}
