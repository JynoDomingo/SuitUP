using Microsoft.EntityFrameworkCore;
using SuitUp.Data;
using SuitUp.Models;

namespace SuitUp.Services;

public record ServiceResult(bool Success, string Message)
{
    public static ServiceResult Ok(string message) => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}

public interface IReservationService
{
    Task<ServiceResult> CancelAsync(int transactionId, string requesterUserId, bool requesterIsAdmin);
    Task<ServiceResult> SetReturnedAsync(int transactionId, bool returned);
}

/// <summary>Rules for cancelling a booking and for checking a rented suit in (back in inventory) or out (with the client).</summary>
public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;

    public ReservationService(ApplicationDbContext db) => _db = db;

    /// <summary>
    /// Cancelling sets the status to Cancelled. AvailabilityService ignores cancelled bookings, so the dates
    /// are free again on the reservation calendar straight away and nobody is blocked by a dead booking.
    /// </summary>
    public async Task<ServiceResult> CancelAsync(int transactionId, string requesterUserId, bool requesterIsAdmin)
    {
        var rental = await _db.Rentals.FirstOrDefaultAsync(r => r.TransactionId == transactionId);
        if (rental == null) return ServiceResult.Fail("Reservation not found.");

        if (!requesterIsAdmin && rental.UserId != requesterUserId)
            return ServiceResult.Fail("You can only cancel your own reservations.");
        if (rental.ReservationStatus == ReservationStatuses.Cancelled)
            return ServiceResult.Fail($"Reservation #{transactionId} is already cancelled.");
        if (rental.IsReturned)
            return ServiceResult.Fail("A completed rental (suit already returned) cannot be cancelled.");
        if (!requesterIsAdmin && rental.StartDate.Date < DateTime.Today)
            return ServiceResult.Fail("This rental has already started. Please contact the boutique to cancel it.");

        rental.ReservationStatus = ReservationStatuses.Cancelled;
        rental.CancelledAt = DateTime.Now;

        // When the boutique cancels on a client's behalf, tell the client.
        if (requesterIsAdmin && rental.UserId != requesterUserId)
        {
            var suitName = await _db.Suits.Where(s => s.SuitId == rental.SuitId).Select(s => s.SuitName).FirstOrDefaultAsync() ?? "your suit";
            _db.Notifications.Add(new Notification
            {
                RecipientUserId = rental.UserId,
                RelatedTransactionId = rental.TransactionId,
                Message = $"Your reservation #{rental.TransactionId} for {suitName} " +
                          $"({rental.StartDate:M/d/yy} - {rental.EndDate:M/d/yy}) was cancelled by the boutique.",
                CreatedAt = DateTime.Now,
                IsRead = false
            });
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"Reservation #{transactionId} was cancelled. Its dates are available again on the calendar.");
    }

    /// <summary>In (back in inventory) is only allowed once the client's balance is 0. Out puts the suit back with the client.</summary>
    public async Task<ServiceResult> SetReturnedAsync(int transactionId, bool returned)
    {
        var rental = await _db.Rentals.FirstOrDefaultAsync(r => r.TransactionId == transactionId);
        if (rental == null) return ServiceResult.Fail("Reservation not found.");

        if (rental.ReservationStatus != ReservationStatuses.Confirmed)
            return ServiceResult.Fail("Only approved reservations can be marked In or Out.");

        if (returned)
        {
            if (rental.RemainingBalance != 0)
                return ServiceResult.Fail($"The suit can only be marked In once the client's balance is \u20B10.00 (still \u20B1{rental.RemainingBalance:N2}).");
            rental.IsReturned = true;
            rental.ReturnedAt = DateTime.Now;
        }
        else
        {
            rental.IsReturned = false;
            rental.ReturnedAt = null;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"Reservation #{transactionId} marked {(returned ? "In (back in inventory)" : "Out (with the client)")}.");
    }
}
