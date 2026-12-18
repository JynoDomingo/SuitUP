using Microsoft.EntityFrameworkCore;
using SuitUp.Data;

namespace SuitUp.Services;

public interface IAvailabilityService
{
    Task<bool> IsAvailableAsync(int suitId, DateTime start, DateTime end, int? excludeTransactionId = null);
    Task<List<DateRange>> GetBlockedRangesAsync(int suitId, int? excludeTransactionId = null);
}

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _db;

    public AvailabilityService(ApplicationDbContext db) => _db = db;

    public async Task<bool> IsAvailableAsync(int suitId, DateTime start, DateTime end, int? excludeTransactionId = null)
    {
        var existing = await _db.Rentals
            .AsNoTracking()
            .Where(r => r.SuitId == suitId && (excludeTransactionId == null || r.TransactionId != excludeTransactionId))
            .Select(r => new { r.StartDate, r.EndDate })
            .ToListAsync();

        return !existing.Any(r => BookingRules.Conflicts(start, end, r.StartDate, r.EndDate));
    }

    public async Task<List<DateRange>> GetBlockedRangesAsync(int suitId, int? excludeTransactionId = null)
    {
        var existing = await _db.Rentals
            .AsNoTracking()
            .Where(r => r.SuitId == suitId && (excludeTransactionId == null || r.TransactionId != excludeTransactionId))
            .Select(r => new { r.StartDate, r.EndDate })
            .ToListAsync();

        return existing
            .Select(r => new DateRange(
                r.StartDate.Date.AddDays(-BookingRules.BufferDays),
                r.EndDate.Date.AddDays(BookingRules.BufferDays)))
            .ToList();
    }
}
