using System.Globalization;
using NUnit.Framework;
using SuitUp.Services;

namespace SuitUp.Tests;

[TestFixture]
public class MeasurementConverterTests
{
    private static decimal Dec(string v) => decimal.Parse(v, CultureInfo.InvariantCulture);

    [TestCase("2.54", "1.0")]
    [TestCase("100", "39.4")]
    [TestCase("50", "19.7")]
    [TestCase("0", "0")]
    public void CmToInches_ConvertsAndRoundsToOneDecimal(string cm, string expected)
    {
        // Arrange / Act
        var inches = MeasurementConverter.CmToInches(Dec(cm));

        // Assert
        Assert.That(inches, Is.EqualTo(Dec(expected)));
    }

    [TestCase("1", "2.5")]
    [TestCase("40", "101.6")]
    [TestCase("39.4", "100.1")]
    [TestCase("0", "0")]
    public void InchesToCm_ConvertsAndRoundsToOneDecimal(string inches, string expected)
    {
        // Arrange / Act
        var cm = MeasurementConverter.InchesToCm(Dec(inches));

        // Assert
        Assert.That(cm, Is.EqualTo(Dec(expected)));
    }
}
