using System.ComponentModel.DataAnnotations;
using NUnit.Framework;
using SuitUp.ViewModels;

namespace SuitUp.Tests;

[TestFixture]
public class ViewModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static RegisterViewModel ValidRegister() => new()
    {
        Email = "client@example.com",
        FullName = "Juan Dela Cruz",
        PhoneNumber = "09171234567",
        Address = "Quezon City",
        Password = "Strong@123",
        ConfirmPassword = "Strong@123"
    };

    [Test]
    public void Register_ValidModel_HasNoErrors()
    {
        // Arrange
        var model = ValidRegister();

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors, Is.Empty);
    }

    [TestCase("0917123456")]     // 10 digits
    [TestCase("091712345678")]   // 12 digits
    [TestCase("0917123456a")]    // contains a letter
    [TestCase("")]               // empty
    public void Register_InvalidPhone_IsRejected(string phone)
    {
        // Arrange
        var model = ValidRegister();
        model.PhoneNumber = phone;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RegisterViewModel.PhoneNumber))), Is.True);
    }

    [Test]
    public void Register_InvalidEmail_IsRejected()
    {
        // Arrange
        var model = ValidRegister();
        model.Email = "not-an-email";

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RegisterViewModel.Email))), Is.True);
    }

    [Test]
    public void Register_MissingAddress_IsRejected()
    {
        // Arrange
        var model = ValidRegister();
        model.Address = string.Empty;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RegisterViewModel.Address))), Is.True);
    }

    [Test]
    public void Register_PasswordMismatch_IsRejected()
    {
        // Arrange
        var model = ValidRegister();
        model.ConfirmPassword = "Different@123";

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RegisterViewModel.ConfirmPassword))), Is.True);
    }

    [Test]
    public void RentalForm_ContactNot11Digits_IsRejected()
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan",
            ContactDetails = "12345",
            StartDate = DateTime.Today,
            EndDate = DateTime.Today
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.ContactDetails))), Is.True);
    }

    [Test]
    public void RentalForm_NegativeCustomizationFee_IsRejected()
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan",
            ContactDetails = "09171234567",
            StartDate = DateTime.Today,
            EndDate = DateTime.Today,
            CustomizationFee = -5m
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.CustomizationFee))), Is.True);
    }
}
