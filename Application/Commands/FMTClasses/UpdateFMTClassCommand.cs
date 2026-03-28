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

public class UpdateFMTClassCommandValidator : AbstractValidator<UpdateFMTClassCommand>
{
    private readonly IFMTClassRepository _fmtClassRepository;

    public UpdateFMTClassCommandValidator(IFMTClassRepository fmtClassRepository)
    {
        _fmtClassRepository = fmtClassRepository;

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("FMT Class ID is required");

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
            .MustAsync(async (command, key, cancellation) =>
            !await _fmtClassRepository.PackageKeyExistsAsync(key, command.Id))
            .WithMessage("This package key is already in use by another class");

        RuleFor(x => x)
            .MustAsync(NotHaveOverlappingIncomeRange)
            .WithMessage("Income range overlaps with an existing class in this category");
    }

    private async Task<bool> NotHaveOverlappingIncomeRange(
        UpdateFMTClassCommand command,
        CancellationToken cancellationToken)
    {
        var currentClass = await _fmtClassRepository.GetByIdAsync(command.Id);
        if (currentClass == null)
            return true;

        var existingClasses = await _fmtClassRepository.GetByTaxCategoryIdAsync(currentClass.TaxCategoryId);

        return !existingClasses.Where(c => c.Id != command.Id).Any(c =>
                (command.GrossIncomeFrom >= c.GrossIncomeFrom && command.GrossIncomeFrom <= c.GrossIncomeTo) ||
                (command.GrossIncomeTo >= c.GrossIncomeFrom && command.GrossIncomeTo <= c.GrossIncomeTo) ||
                (command.GrossIncomeFrom <= c.GrossIncomeFrom && command.GrossIncomeTo >= c.GrossIncomeTo));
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
            userMessage: "Please login to perform this action",
            logMessage: "UpdateFMTClass: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var fmtClass = await _repository.GetByIdAsync(request.Id);

        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "FMT Class not found",
                logMessage: $"UpdateFMTClass failed: Class {request.Id} not found",
                errorCode: ErrorCodes.FmtClassNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var oldClassName = fmtClass.ClassName;
        var oldPlanName = fmtClass.PlanName;

        fmtClass.ClassName = request.ClassName.Trim();
        fmtClass.PlanName = request.PlanName.Trim();
        fmtClass.Description = request.Description?.Trim();
        fmtClass.GrossIncomeFrom = request.GrossIncomeFrom;
        fmtClass.GrossIncomeTo = request.GrossIncomeTo;
        fmtClass.CostForFourInstallment = request.CostForFourInstallment;
        fmtClass.CostForPayOnce = request.CostForPayOnce;
        fmtClass.TaxReturnsPackageKey = request.TaxReturnsPackageKey;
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
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return Unit.Value;
    }
}
