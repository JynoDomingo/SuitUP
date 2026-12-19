using System.ComponentModel.DataAnnotations;

namespace SuitUp.ViewModels;

public class RegisterViewModel
{
    // Only Gmail and Yahoo addresses can register. Written with explicit [Gg]-style classes (no inline (?i) flag)
    // so the very same pattern also works in the browser through jQuery unobtrusive validation.
    public const string AllowedEmailPattern =
        @"^[A-Za-z0-9._%+\-]+@(?:[Gg][Mm][Aa][Ii][Ll]\.[Cc][Oo][Mm]|[Yy][Aa][Hh][Oo][Oo]\.[Cc][Oo][Mm](?:\.[Pp][Hh])?)$";

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [RegularExpression(AllowedEmailPattern, ErrorMessage = "Only Gmail (@gmail.com) and Yahoo (@yahoo.com, @yahoo.com.ph) addresses are accepted.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must be exactly 11 digits.")]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}
