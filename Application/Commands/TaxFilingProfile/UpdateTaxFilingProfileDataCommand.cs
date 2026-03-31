using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxFilingProfile;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class UpdateTaxFilingProfileDataCommand : IRequest
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }

    [StringLength(11, MinimumLength = 11, ErrorMessage = "NIN must be 11 digits")]
    public string? NIN { get; set; }

    [MaxLength(20)]
    public string? TIN { get; set; }

    [MaxLength(20)]
    public string? CACRegistrationNo { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }
}

public class UpdateTaxFilingProfileDataCommandValidator : AbstractValidator<UpdateTaxFilingProfileDataCommand>
{
    public UpdateTaxFilingProfileDataCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        // At least one field must be provided
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.NIN)
                     || !string.IsNullOrWhiteSpace(x.TIN)
                     || !string.IsNullOrWhiteSpace(x.CACRegistrationNo)
                     || !string.IsNullOrWhiteSpace(x.Address))
            .WithMessage("At least one field (NIN, TIN, CACRegistrationNo, or Address) must be provided");

        RuleFor(x => x.NIN)
            .Length(11).WithMessage("NIN must be 11 digits")
            .Matches(@"^\d{11}$").WithMessage("NIN must contain only digits")
            .When(x => !string.IsNullOrWhiteSpace(x.NIN));

        RuleFor(x => x.TIN)
            .MaximumLength(20).WithMessage("TIN cannot exceed 20 characters")
            .Matches(@"^[a-zA-Z0-9\-]+$").WithMessage("TIN contains invalid characters")
            .When(x => !string.IsNullOrWhiteSpace(x.TIN));

        RuleFor(x => x.CACRegistrationNo)
            .MaximumLength(20).WithMessage("CAC Registration Number cannot exceed 20 characters")
            .Matches(@"^[a-zA-Z0-9\-/]+$").WithMessage("CAC Registration Number contains invalid characters")
            .When(x => !string.IsNullOrWhiteSpace(x.CACRegistrationNo));

        // Address fields: if Address is provided, City/State/Country are required
        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City/LGA/Town is required when providing an address")
            .MaximumLength(100).WithMessage("City cannot exceed 100 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Address));

        RuleFor(x => x.State)
            .NotEmpty().WithMessage("State is required when providing an address")
            .MaximumLength(100).WithMessage("State cannot exceed 100 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Address));

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("Country is required when providing an address")
            .MaximumLength(100).WithMessage("Country cannot exceed 100 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Address));

        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address cannot exceed 300 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Address));

        RuleFor(x => x.ZipCode)
            .MaximumLength(20).WithMessage("Zip/Postal code cannot exceed 20 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.ZipCode));
    }
}

public class UpdateTaxFilingProfileDataCommandHandler : IRequestHandler<UpdateTaxFilingProfileDataCommand>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ITaxFilingProfileDataRepository _profileDataRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public UpdateTaxFilingProfileDataCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ITaxFilingProfileDataRepository profileDataRepository,
        IFMTClassRepository fmtClassRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _profileDataRepository = profileDataRepository;
        _fmtClassRepository = fmtClassRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task Handle(UpdateTaxFilingProfileDataCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "UpdateTaxFilingProfileData: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"UpdateTaxFilingProfileData: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.TaxFilingCaseNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to tax filing case",
                logMessage: $"UpdateTaxFilingProfileData: User {userId} attempted to access TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        // Determine category group
        var fmtClass = await _fmtClassRepository.GetByIdAsync(taxFilingCase.FMTClassId);
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)(fmtClass?.TaxReturnsPackageKey ?? 0));
        var isIndividual = categoryGroup == TaxCategoryName.PIT_Individuals;

        // Reject fields that don't apply to this profile type
        ValidateFieldsForProfileType(request, isIndividual, categoryGroup);

        // Load or create profile data
        var profileData = await _profileDataRepository.FirstOrDefaultTrackedAsync(p => p.TaxFilingCaseId == request.TaxFilingCaseId, cancellationToken);
        var isNew = profileData == null;

        if (isNew)
        {
            profileData = new TaxFilingProfileData(userId, request.TaxFilingCaseId);
        }

        // Apply fields in dependency order, enforcing prerequisite rules
        var taxFilingCaseChanged = false;

        // Step 1: NIN (Individual) or CAC (Business)
        if (isIndividual && !string.IsNullOrWhiteSpace(request.NIN))
        {
            profileData!.NIN = request.NIN;
            taxFilingCase.NIN = request.NIN;
            taxFilingCaseChanged = true;
        }

        if (!isIndividual && !string.IsNullOrWhiteSpace(request.CACRegistrationNo))
        {
            profileData!.CACRegistrationNo = request.CACRegistrationNo;
            taxFilingCase.CACNo = request.CACRegistrationNo;
            taxFilingCaseChanged = true;
        }

        // Step 2: TIN (requires NIN or CAC to already exist)
        if (!string.IsNullOrWhiteSpace(request.TIN))
        {
            var hasPrerequisite = isIndividual
                ? !string.IsNullOrWhiteSpace(profileData!.NIN)
                : !string.IsNullOrWhiteSpace(profileData!.CACRegistrationNo);

            if (!hasPrerequisite)
            {
                var prerequisite = isIndividual ? "NIN" : "CAC Registration Number";
                throw new DomainException(
                    userMessage: $"Please provide your {prerequisite} before adding your TIN",
                    logMessage: $"UpdateTaxFilingProfileData: {prerequisite} not yet provided for TaxFilingCase {request.TaxFilingCaseId}",
                    errorCode: ErrorCodes.PrerequisiteNotMet,
                    statusCode: StatusCodes.PreconditionFailed);
            }

            profileData!.TIN = request.TIN;
            taxFilingCase.TIN = request.TIN;
            taxFilingCaseChanged = true;
        }

        // Step 3: Address (no prerequisite — frontend may allow address entry at any time)
        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            profileData!.Address = request.Address;
            profileData.City = request.City;
            profileData.State = request.State;
            profileData.Country = request.Country;
            profileData.ZipCode = request.ZipCode;
        }

        // Persist
        if (isNew)
        {
            await _profileDataRepository.CreateAsync(profileData!);
        }
        else
        {
            profileData!.UpdatedAt = DateTime.UtcNow;
            await _profileDataRepository.UpdateAsync(profileData);
        }

        if (taxFilingCaseChanged)
        {
            taxFilingCase.UpdatedAt = DateTime.UtcNow;
            await _taxFilingCaseRepository.UpdateAsync(taxFilingCase);
        }

        _logger.LogInfo("User {UserId}: Profile data updated for TaxFilingCase {TaxFilingCaseId}", userId, request.TaxFilingCaseId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TAX_PROFILE_DATA_SAVED,
            userId,
            userContext?.Email,
            userContext?.Roles?.ToList(),
            userContext?.IpAddress,
            null,
            request.TaxFilingCaseId,
            request);
    }

    private static void ValidateFieldsForProfileType(UpdateTaxFilingProfileDataCommand request, bool isIndividual, string categoryGroup)
    {
        if (isIndividual && !string.IsNullOrWhiteSpace(request.CACRegistrationNo))
        {
            throw new DomainException(
                userMessage: "CAC Registration Number is not applicable for individual tax profiles. Please provide your NIN instead",
                logMessage: $"UpdateTaxFilingProfileData: CAC provided for individual profile (category: {categoryGroup})",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }

        if (!isIndividual && !string.IsNullOrWhiteSpace(request.NIN))
        {
            throw new DomainException(
                userMessage: "NIN is not applicable for business or company tax profiles. Please provide your CAC Registration Number instead",
                logMessage: $"UpdateTaxFilingProfileData: NIN provided for business/company profile (category: {categoryGroup})",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }
    }
}
