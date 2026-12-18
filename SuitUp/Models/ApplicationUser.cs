using Microsoft.AspNetCore.Identity;

namespace SuitUp.Models;

// Email/UserName/PasswordHash/PhoneNumber come from IdentityUser (passwords are salted + hashed).
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}
