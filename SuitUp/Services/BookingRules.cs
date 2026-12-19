namespace SuitUp.Services;

public record DateRange(DateTime From, DateTime To);

public static class BookingRules
{
    /// <summary>Mandatory gap (in days) between two bookings of the same suit.</summary>
    public const int BufferDays = 1;

    /// <summary>True when the new booking overlaps an existing one once the 1-day buffer is applied.</summary>
    public static bool Conflicts(DateTime newStart, DateTime newEnd, DateTime existingStart, DateTime existingEnd)
        => newStart.Date <= existingEnd.Date.AddDays(BufferDays)
        && newEnd.Date >= existingStart.Date.AddDays(-BufferDays);
}
