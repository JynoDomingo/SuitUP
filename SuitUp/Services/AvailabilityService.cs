using Microsoft.EntityFrameworkCore;
using SuitUp.Data;
using SuitUp.Models;

namespace SuitUp.Services;

public interface IAvailabilityService
{
    Task<bool> IsAvailableAsync(int suitId, DateTime start, DateTime end, int? excludeTransactionId = null);
    Task<List<DateRange>> GetBlockedRangesAsync(int suitId, int? excludeTransactionId = null);
    Task<List<DateRange>> GetReservedRangesAsync(int suitId, int? excludeTransactionId = null);
}

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _db;

    public AvailabilityService(ApplicationDbContext db) => _db = db;

    // Cancelled bookings never block the calendar: the client did not go through with them.
    private IQueryable<Rental> ActiveBookings(int suitId, int? excludeTransactionId)
        => _db.Rentals
            .AsNoTracking()
            .Where(r => r.SuitId == suitId
                     && r.ReservationStatus != ReservationStatuses.Cancelled
                     && (excludeTransactionId == null || r.TransactionId != excludeTransactionId));

    public async Task<bool> IsAvailableAsync(int suitId, DateTime start, DateTime end, int? excludeTransactionId = null)
    {
        var existing = await ActiveBookings(suitId, excludeTransactionId)
            .Select(r => new { r.StartDate, r.EndDate })
            .ToListAsync();

        return !existing.Any(r => BookingRules.Conflicts(start, end, r.StartDate, r.EndDate));
    }

    /// <summary>The reserved dates plus the 1-day buffer on both sides (what the calendar disables).</summary>
    public async Task<List<DateRange>> GetBlockedRangesAsync(int suitId, int? excludeTransactionId = null)
    {
        var reserved = await GetReservedRangesAsync(suitId, excludeTransactionId);

        return reserved
            .Select(r => new DateRange(
                r.From.AddDays(-BookingRules.BufferDays),
                r.To.AddDays(BookingRules.BufferDays)))
            .ToList();
    }

    /// <summary>The dates that are actually booked (no buffer), used to mark them as "Reserved" on the calendar.</summary>
    public async Task<List<DateRange>> GetReservedRangesAsync(int suitId, int? excludeTransactionId = null)
    {
        var existing = await ActiveBookings(suitId, excludeTransactionId)
            .Select(r => new { r.StartDate, r.EndDate })
            .ToListAsync();

        return existing
            .OrderBy(r => r.StartDate)
            .Select(r => new DateRange(r.StartDate.Date, r.EndDate.Date))
            .ToList();
    }
}
