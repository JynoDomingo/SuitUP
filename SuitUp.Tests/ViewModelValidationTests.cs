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
        Email = "client@gmail.com",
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

    [TestCase("juan@gmail.com")]
    [TestCase("Juan.Dela_Cruz+1@Gmail.com")]
    [TestCase("juan@yahoo.com")]
    [TestCase("juan@yahoo.com.ph")]
    public void Register_GmailOrYahooEmail_IsAccepted(string email)
    {
        // Arrange
        var model = ValidRegister();
        model.Email = email;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RegisterViewModel.Email))), Is.False);
    }

    [TestCase("juan@outlook.com")]
    [TestCase("juan@hotmail.com")]
    [TestCase("juan@example.com")]
    [TestCase("juan@gmail.org")]
    [TestCase("juan@mail.gmail.com")]
    [TestCase("juan@gmail.com.evil.com")]
    public void Register_OtherEmailDomains_AreRejected(string email)
    {
        // Arrange
        var model = ValidRegister();
        model.Email = email;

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

    [TestCase("XXL")]
    [TestCase("s")]
    [TestCase("Medium")]
    public void RentalForm_InvalidSize_IsRejected(string size)
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan",
            ContactDetails = "09171234567",
            StartDate = DateTime.Today,
            EndDate = DateTime.Today,
            Size = size
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.Size))), Is.True);
    }

    [TestCase("S")]
    [TestCase("M")]
    [TestCase("L")]
    [TestCase("XL")]
    public void RentalForm_ValidSize_IsAccepted(string size)
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan",
            ContactDetails = "09171234567",
            StartDate = DateTime.Today,
            EndDate = DateTime.Today,
            Size = size
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.Size))), Is.False);
    }

    [Test]
    public void RentalForm_MissingSize_IsRejected()
    {
        // Arrange
        var model = new RentalFormViewModel { ClientName = "Juan", ContactDetails = "09171234567", StartDate = DateTime.Today, EndDate = DateTime.Today };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.Size))), Is.True);
    }

    [TestCase("59.9")]
    [TestCase("200.1")]
    public void RentalForm_ChestOutOfRange_IsRejected(string chest)
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan", ContactDetails = "09171234567", StartDate = DateTime.Today, EndDate = DateTime.Today,
            Size = "M", Resizing = true,
            ChestCm = decimal.Parse(chest, System.Globalization.CultureInfo.InvariantCulture), WaistCm = 80m, ShoulderCm = 45m
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.ChestCm))), Is.True);
    }

    [Test]
    public void RentalForm_FittingWithoutMeasurements_IsRejected()
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan", ContactDetails = "09171234567", StartDate = DateTime.Today, EndDate = DateTime.Today,
            Size = "M", Resizing = true
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.ChestCm))), Is.True);
            Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.WaistCm))), Is.True);
            Assert.That(errors.Any(e => e.MemberNames.Contains(nameof(RentalFormViewModel.ShoulderCm))), Is.True);
        });
    }

    [Test]
    public void RentalForm_FittingWithAllMeasurements_IsAccepted()
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan", ContactDetails = "09171234567", StartDate = DateTime.Today, EndDate = DateTime.Today,
            Size = "M", Resizing = true, ChestCm = 100m, WaistCm = 85m, ShoulderCm = 45m
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors, Is.Empty);
    }

    [Test]
    public void RentalForm_NoFitting_DoesNotRequireMeasurements()
    {
        // Arrange
        var model = new RentalFormViewModel
        {
            ClientName = "Juan", ContactDetails = "09171234567", StartDate = DateTime.Today, EndDate = DateTime.Today,
            Size = "M", Resizing = false
        };

        // Act
        var errors = Validate(model);

        // Assert
        Assert.That(errors, Is.Empty);
    }
}
