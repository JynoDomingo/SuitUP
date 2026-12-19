using SuitUp.Models;

namespace SuitUp.ViewModels;

public record MonthOption(string Value, string Label);

public class SuitHistoryGroup
{
    public Suit Suit { get; set; } = null!;
    public List<Rental> Entries { get; set; } = new();
}

public class SuitHistoryViewModel
{
    public string SelectedMonth { get; set; } = string.Empty;      // yyyy-MM
    public string SelectedMonthLabel { get; set; } = string.Empty; // e.g. "December 2026"
    public int? SuitId { get; set; }
    public List<MonthOption> Months { get; set; } = new();
    public List<Suit> Suits { get; set; } = new();
    public List<SuitHistoryGroup> Groups { get; set; } = new();

    public IEnumerable<Rental> AllEntries => Groups.SelectMany(g => g.Entries);
    public int TotalEntries => AllEntries.Count();
    public int OutCount => AllEntries.Count(e => !e.IsCancelled && !e.IsReturned);
    public int InCount => AllEntries.Count(e => !e.IsCancelled && e.IsReturned);
    public int CancelledCount => AllEntries.Count(e => e.IsCancelled);
}
