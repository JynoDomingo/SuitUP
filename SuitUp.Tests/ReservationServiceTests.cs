using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SuitUp.Data;
using SuitUp.Models;
using SuitUp.Services;

namespace SuitUp.Tests;

[TestFixture]
public class ReservationServiceTests
{
    private ApplicationDbContext _db = null!;
    private ReservationService _sut = null!;
    private AvailabilityService _availability = null!;

    private static DateTime Start => DateTime.Today.AddDays(10);
    private static DateTime End => DateTime.Today.AddDays(12);

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _db.Suits.Add(new Suit { SuitId = 1, SuitName = "Classic Black Tuxedo", BasePrice = 1500m });
        _db.SaveChanges();

        _sut = new ReservationService(_db);
        _availability = new AvailabilityService(_db);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private async Task<Rental> AddRentalAsync(string status, decimal balance = 850m,
        DateTime? start = null, DateTime? end = null, string userId = "client-1")
    {
        var rental = new Rental
        {
            SuitId = 1,
            UserId = userId,
            ClientName = "Test Client",
            ContactDetails = "09123456789",
            Size = "M",
            StartDate = start ?? Start,
            EndDate = end ?? End,
            TotalPrice = 1700m,
            DownPayment = 850m,
            RemainingBalance = balance,
            ReservationStatus = status
        };
        _db.Rentals.Add(rental);
        await _db.SaveChangesAsync();
        return rental;
    }

    // ----- The cancellation scenario: approved booking, client cancels, calendar frees the dates -----

    [Test]
    public async Task Cancel_ApprovedBooking_ReleasesTheDatesOnTheCalendar()
    {
        // Arrange: a client books and the admin approves, so the dates are blocked for everybody else.
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);
        var availableBefore = await _availability.IsAvailableAsync(1, Start, End);
        var blockedBefore = await _availability.GetBlockedRangesAsync(1);
        var reservedBefore = await _availability.GetReservedRangesAsync(1);

        // Act: the client cancels.
        var result = await _sut.CancelAsync(rental.TransactionId, "client-1", requesterIsAdmin: false);

        // Assert: the suit is available again for exactly those dates.
        var stored = await _db.Rentals.FindAsync(rental.TransactionId);
        var availableAfter = await _availability.IsAvailableAsync(1, Start, End);
        var blockedAfter = await _availability.GetBlockedRangesAsync(1);
        var reservedAfter = await _availability.GetReservedRangesAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(availableBefore, Is.False);
            Assert.That(blockedBefore, Has.Count.EqualTo(1));
            Assert.That(reservedBefore, Has.Count.EqualTo(1));
            Assert.That(result.Success, Is.True);
            Assert.That(stored!.ReservationStatus, Is.EqualTo(ReservationStatuses.Cancelled));
            Assert.That(stored.CancelledAt, Is.Not.Null);
            Assert.That(availableAfter, Is.True);
            Assert.That(blockedAfter, Is.Empty);
            Assert.That(reservedAfter, Is.Empty);
        });
    }

    [Test]
    public async Task Cancel_ApprovedBooking_AnotherClientCanNowBookTheSameDates()
    {
        // Arrange
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);
        await _sut.CancelAsync(rental.TransactionId, "client-1", false);

        // Act: a second client books the same suit on the same dates.
        await AddRentalAsync(ReservationStatuses.Pending, userId: "client-2");

        // Assert: the new booking now holds the dates, the cancelled one does not.
        Assert.That(await _availability.GetReservedRangesAsync(1), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Cancel_PendingBooking_AlsoReleasesTheDates()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Pending);

        var result = await _sut.CancelAsync(rental.TransactionId, "client-1", false);
        var available = await _availability.IsAvailableAsync(1, Start, End);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(available, Is.True);
        });
    }

    [Test]
    public async Task Cancel_AnotherClientsBooking_IsRejectedAndDatesStayBlocked()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);

        var result = await _sut.CancelAsync(rental.TransactionId, "someone-else", false);
        var available = await _availability.IsAvailableAsync(1, Start, End);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(available, Is.False);
        });
    }

    [Test]
    public async Task Cancel_AlreadyStartedBooking_ByClient_IsRejected()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, start: DateTime.Today.AddDays(-1), end: DateTime.Today.AddDays(1));

        var result = await _sut.CancelAsync(rental.TransactionId, "client-1", false);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public async Task Cancel_AlreadyStartedBooking_ByAdmin_Succeeds()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, start: DateTime.Today.AddDays(-1), end: DateTime.Today.AddDays(1));

        var result = await _sut.CancelAsync(rental.TransactionId, "admin-1", requesterIsAdmin: true);

        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task Cancel_ByAdmin_NotifiesTheClient()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);

        await _sut.CancelAsync(rental.TransactionId, "admin-1", requesterIsAdmin: true);

        var notes = await _db.Notifications.ToListAsync();
        Assert.That(notes, Has.Count.EqualTo(1));
        Assert.That(notes[0].RecipientUserId, Is.EqualTo("client-1"));
    }

    [Test]
    public async Task Cancel_ByClient_DoesNotCreateANotification()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);

        await _sut.CancelAsync(rental.TransactionId, "client-1", false);

        Assert.That(await _db.Notifications.CountAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Cancel_AlreadyCancelled_IsRejected()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Cancelled);

        var result = await _sut.CancelAsync(rental.TransactionId, "client-1", false);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public async Task Cancel_AlreadyReturnedSuit_IsRejected()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, balance: 0m);
        await _sut.SetReturnedAsync(rental.TransactionId, true);

        var result = await _sut.CancelAsync(rental.TransactionId, "admin-1", true);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public async Task Cancel_UnknownReservation_ReturnsFailure()
    {
        var result = await _sut.CancelAsync(999, "client-1", false);

        Assert.That(result.Success, Is.False);
    }

    // ----- Suit In / Out (In only when the balance is 0) -----

    [Test]
    public async Task SetReturned_WithOutstandingBalance_IsRejected()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, balance: 100m);

        var result = await _sut.SetReturnedAsync(rental.TransactionId, true);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(rental.IsReturned, Is.False);
            Assert.That(rental.InventoryState, Is.EqualTo(InventoryStates.Out));
        });
    }

    [Test]
    public async Task SetReturned_WithZeroBalance_MarksTheSuitIn()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, balance: 0m);

        var result = await _sut.SetReturnedAsync(rental.TransactionId, true);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(rental.IsReturned, Is.True);
            Assert.That(rental.ReturnedAt, Is.Not.Null);
            Assert.That(rental.InventoryState, Is.EqualTo(InventoryStates.In));
        });
    }

    [Test]
    public async Task SetReturned_False_PutsTheSuitBackOut()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed, balance: 0m);
        await _sut.SetReturnedAsync(rental.TransactionId, true);

        var result = await _sut.SetReturnedAsync(rental.TransactionId, false);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(rental.IsReturned, Is.False);
            Assert.That(rental.ReturnedAt, Is.Null);
            Assert.That(rental.InventoryState, Is.EqualTo(InventoryStates.Out));
        });
    }

    [Test]
    public async Task SetReturned_PendingBooking_IsRejected()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Pending, balance: 0m);

        var result = await _sut.SetReturnedAsync(rental.TransactionId, true);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public async Task InventoryState_ConfirmedAndNotReturned_IsOut()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);

        Assert.That(rental.InventoryState, Is.EqualTo(InventoryStates.Out));
    }

    [Test]
    public async Task InventoryState_Cancelled_IsIn()
    {
        var rental = await AddRentalAsync(ReservationStatuses.Confirmed);
        await _sut.CancelAsync(rental.TransactionId, "client-1", false);

        Assert.That(rental.InventoryState, Is.EqualTo(InventoryStates.In));
    }
}
