using Application.Commands.Auth;
using Application.Common.Mappings;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class RegisterRequest : IMapFrom<RegisterUserCommand>
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string FirstName { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string LastName { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [Phone]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    public string Password { get; set; }

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }

    [Required]
    public bool AgreeTermsAndConditions { get; set; }

    public RegistrationPath? FromPath { get; set; }

    private UserRole Role { get; set; } = UserRole.TaxPayer;
}
