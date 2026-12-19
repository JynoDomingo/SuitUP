using NUnit.Framework;
using SuitUp.Services;

namespace SuitUp.Tests;

[TestFixture]
public class PricingServiceTests
{
    private PricingService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new PricingService();

    [Test]
    public void CalculateTotal_NoServices_ReturnsBasePrice()
    {
        // Arrange
        var basePrice = 1500m;

        // Act
        var total = _sut.CalculateTotal(basePrice, false, 0m, false);

        // Assert
        Assert.That(total, Is.EqualTo(1500m));
    }

    [Test]
    public void CalculateTotal_WithResizing_Adds200()
    {
        // Arrange / Act
        var total = _sut.CalculateTotal(1500m, true, 0m, false);

        // Assert
        Assert.That(total, Is.EqualTo(1700m));
    }

    [Test]
    public void CalculateTotal_WithAccessories_Adds400()
    {
        // Arrange / Act
        var total = _sut.CalculateTotal(1500m, false, 0m, true);

        // Assert
        Assert.That(total, Is.EqualTo(1900m));
    }

    [Test]
    public void CalculateTotal_AllServices_SumsEverything()
    {
        // Arrange / Act
        var total = _sut.CalculateTotal(1000m, true, 350m, true);

        // Assert  (1000 + 200 + 350 + 400)
        Assert.That(total, Is.EqualTo(1950m));
    }

    [Test]
    public void CalculateTotal_NegativeCustomization_Throws()
    {
        // Arrange / Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.CalculateTotal(1000m, false, -1m, false));
    }

    [Test]
    public void Calculate_DownPaymentBelowTotal_ComputesRemainingBalance()
    {
        // Arrange / Act
        var result = _sut.Calculate(1500m, true, 0m, false, 1000m);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.TotalPrice, Is.EqualTo(1700m));
            Assert.That(result.RemainingBalance, Is.EqualTo(700m));
            Assert.That(result.ResizingFee, Is.EqualTo(200m));
        });
    }

    [Test]
    public void Calculate_DownPaymentEqualsTotal_BalanceIsZero()
    {
        // Arrange / Act
        var result = _sut.Calculate(1500m, false, 0m, false, 1500m);

        // Assert
        Assert.That(result.RemainingBalance, Is.EqualTo(0m));
    }

    [Test]
    public void Calculate_DownPaymentExceedsTotal_Throws()
    {
        // Arrange / Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.Calculate(1500m, false, 0m, false, 1500.01m));
    }

    [Test]
    public void Calculate_NegativeDownPayment_Throws()
    {
        // Arrange / Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.Calculate(1500m, false, 0m, false, -1m));
    }

    [Test]
    public void Calculate_DownPaymentBelowHalf_Throws()
    {
        // Arrange / Act / Assert  (half of 1500 is 750)
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.Calculate(1500m, false, 0m, false, 749.99m));
    }

    [Test]
    public void Calculate_DownPaymentExactlyHalf_IsAccepted()
    {
        // Arrange / Act
        var result = _sut.Calculate(1500m, false, 0m, false, 750m);

        // Assert
        Assert.That(result.RemainingBalance, Is.EqualTo(750m));
    }

    // double -> decimal via its shortest round-trip text, so 39.4d becomes exactly 39.4m
    private static decimal D(double v) =>
        decimal.Parse(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);

    [TestCase(1500, 750)]
    [TestCase(1700, 850)]
    [TestCase(1000.05, 500.03)]   // half-centavo rounds up
    public void MinimumDownPayment_IsHalfOfTotal(double total, double expected)
    {
        // Arrange / Act
        var min = _sut.MinimumDownPayment(D(total));

        // Assert
        Assert.That(min, Is.EqualTo(D(expected)));
    }
}
