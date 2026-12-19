using NUnit.Framework;
using SuitUp.Services;

namespace SuitUp.Tests;

[TestFixture]
public class BookingRulesTests
{
    // Existing booking: June 10 - June 15, 2026. Buffer = 1 day.
    private static readonly DateTime ExistingStart = new(2026, 6, 10);
    private static readonly DateTime ExistingEnd = new(2026, 6, 15);

    [TestCase(1, 5, false)]    // well before
    [TestCase(1, 8, false)]    // ends 2 days before start (buffer day 9 is free)
    [TestCase(1, 9, true)]     // ends on the buffer day before start
    [TestCase(8, 12, true)]    // overlaps the start
    [TestCase(11, 13, true)]   // inside the existing booking
    [TestCase(14, 20, true)]   // overlaps the end
    [TestCase(16, 20, true)]   // starts on the buffer day after end
    [TestCase(17, 20, false)]  // starts 2 days after end
    public void Conflicts_ReturnsExpectedResult(int newStartDay, int newEndDay, bool expected)
    {
        // Arrange
        var newStart = new DateTime(2026, 6, newStartDay);
        var newEnd = new DateTime(2026, 6, newEndDay);

        // Act
        var result = BookingRules.Conflicts(newStart, newEnd, ExistingStart, ExistingEnd);

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void Conflicts_IgnoresTimeOfDay()
    {
        // Arrange
        var newStart = new DateTime(2026, 6, 17, 23, 59, 0);
        var newEnd = new DateTime(2026, 6, 18, 8, 0, 0);

        // Act
        var result = BookingRules.Conflicts(newStart, newEnd, ExistingStart, ExistingEnd);

        // Assert
        Assert.That(result, Is.False);
    }
}
