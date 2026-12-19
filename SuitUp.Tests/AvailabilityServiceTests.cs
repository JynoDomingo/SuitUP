using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SuitUp.Data;
using SuitUp.Models;
using SuitUp.Services;

namespace SuitUp.Tests;

[TestFixture]
public class AvailabilityServiceTests
{
    private ApplicationDbContext _db = null!;
    private AvailabilityService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _sut = new AvailabilityService(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private async Task<int> AddRentalAsync(int suitId, DateTime start, DateTime end, string status = ReservationStatuses.Pending)
    {
        var rental = new Rental
        {
            SuitId = suitId,
            UserId = "user-1",
            ClientName = "Test Client",
            ContactDetails = "09123456789",
            StartDate = start,
            EndDate = end,
            ReservationStatus = status
        };
        _db.Rentals.Add(rental);
        await _db.SaveChangesAsync();
        return rental.TransactionId;
    }

    [Test]
    public async Task IsAvailableAsync_NoBookings_ReturnsTrue()
    {
        // Arrange / Act
        var result = await _sut.IsAvailableAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 12));

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task IsAvailableAsync_OverlappingBooking_ReturnsFalse()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Act
        var result = await _sut.IsAvailableAsync(1, new DateTime(2026, 6, 12), new DateTime(2026, 6, 18));

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task IsAvailableAsync_StartsOnBufferDay_ReturnsFalse()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Act
        var result = await _sut.IsAvailableAsync(1, new DateTime(2026, 6, 16), new DateTime(2026, 6, 18));

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task IsAvailableAsync_DifferentSuit_ReturnsTrue()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Act
        var result = await _sut.IsAvailableAsync(2, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task IsAvailableAsync_ExcludingOwnBooking_ReturnsTrue()
    {
        // Arrange
        var id = await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Act
        var result = await _sut.IsAvailableAsync(1, new DateTime(2026, 6, 11), new DateTime(2026, 6, 14), excludeTransactionId: id);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task GetBlockedRangesAsync_AppliesOneDayBufferOnBothSides()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Act
        var ranges = await _sut.GetBlockedRangesAsync(1);

        // Assert
        Assert.That(ranges, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(ranges[0].From, Is.EqualTo(new DateTime(2026, 6, 9)));
            Assert.That(ranges[0].To, Is.EqualTo(new DateTime(2026, 6, 16)));
        });
    }

    [Test]
    public async Task IsAvailableAsync_CancelledBooking_DoesNotBlockTheDates()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15), ReservationStatuses.Cancelled);

        // Act
        var result = await _sut.IsAvailableAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task GetBlockedRangesAsync_IgnoresCancelledBookings()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15), ReservationStatuses.Cancelled);
        await AddRentalAsync(1, new DateTime(2026, 7, 1), new DateTime(2026, 7, 3), ReservationStatuses.Confirmed);

        // Act
        var ranges = await _sut.GetBlockedRangesAsync(1);

        // Assert
        Assert.That(ranges, Has.Count.EqualTo(1));
        Assert.That(ranges[0].From, Is.EqualTo(new DateTime(2026, 6, 30)));
    }

    [Test]
    public async Task GetReservedRangesAsync_ReturnsBookedDatesWithoutBuffer_InDateOrder()
    {
        // Arrange
        await AddRentalAsync(1, new DateTime(2026, 7, 1), new DateTime(2026, 7, 3), ReservationStatuses.Confirmed);
        await AddRentalAsync(1, new DateTime(2026, 6, 10), new DateTime(2026, 6, 15));
        await AddRentalAsync(2, new DateTime(2026, 6, 20), new DateTime(2026, 6, 22));   // other suit

        // Act
        var ranges = await _sut.GetReservedRangesAsync(1);

        // Assert
        Assert.That(ranges, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(ranges[0], Is.EqualTo(new DateRange(new DateTime(2026, 6, 10), new DateTime(2026, 6, 15))));
            Assert.That(ranges[1], Is.EqualTo(new DateRange(new DateTime(2026, 7, 1), new DateTime(2026, 7, 3))));
        });
    }
}
