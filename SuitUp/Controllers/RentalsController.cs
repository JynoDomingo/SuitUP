using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuitUp.Data;
using SuitUp.Models;
using SuitUp.Services;
using SuitUp.ViewModels;

namespace SuitUp.Controllers;

[Authorize]
public class RentalsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPricingService _pricing;
    private readonly IAvailabilityService _availability;
    private readonly IReservationService _reservations;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalsController(ApplicationDbContext db, IPricingService pricing,
        IAvailabilityService availability, IReservationService reservations,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _pricing = pricing;
        _availability = availability;
        _reservations = reservations;
        _userManager = userManager;
    }

    // ----- Calendar data (public, dates only) -----
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> BlockedDates(int suitId, int? exclude)
    {
        // reservedFrom/reservedTo = the booked dates (shown as "Reserved");
        // from/to = the same range plus the 1-day buffer on each side (what the calendar disables).
        var reserved = await _availability.GetReservedRangesAsync(suitId, exclude);
        return Json(reserved.Select(r => new
        {
            from = r.From.AddDays(-BookingRules.BufferDays).ToString("yyyy-MM-dd"),
            to = r.To.AddDays(BookingRules.BufferDays).ToString("yyyy-MM-dd"),
            reservedFrom = r.From.ToString("yyyy-MM-dd"),
            reservedTo = r.To.ToString("yyyy-MM-dd")
        }));
    }

    // ----- Client: create booking -----
    [HttpGet]
    public async Task<IActionResult> Create(int suitId)
    {
        var suit = await _db.Suits.AsNoTracking().FirstOrDefaultAsync(s => s.SuitId == suitId);
        if (suit == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        return View("Form", new RentalFormViewModel
        {
            SuitId = suit.SuitId,
            SuitName = suit.SuitName,
            SuitImagePath = suit.ImagePath,
            BasePrice = suit.BasePrice,
            ClientName = user?.FullName ?? string.Empty,
            ContactDetails = user?.PhoneNumber ?? string.Empty,
            DownPayment = _pricing.MinimumDownPayment(suit.BasePrice)   // defaults to half of the base price
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalFormViewModel vm)
    {
        var suit = await ValidateRentalAsync(vm, excludeTransactionId: null);
        if (!ModelState.IsValid || suit == null) return View("Form", vm);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var pricing = _pricing.Calculate(suit.BasePrice, vm.Resizing, vm.CustomizationFee, vm.Accessories, vm.DownPayment);
        var rental = new Rental
        {
            SuitId = suit.SuitId,
            UserId = user.Id,
            ClientName = vm.ClientName.Trim(),
            ContactDetails = vm.ContactDetails,
            StartDate = vm.StartDate!.Value.Date,
            EndDate = vm.EndDate!.Value.Date,
            Size = vm.Size!,
            ChestCm = vm.Resizing ? Math.Round(vm.ChestCm!.Value, 1) : null,
            WaistCm = vm.Resizing ? Math.Round(vm.WaistCm!.Value, 1) : null,
            ShoulderCm = vm.Resizing ? Math.Round(vm.ShoulderCm!.Value, 1) : null,
            ResizingFee = pricing.ResizingFee,
            CustomizationFee = pricing.CustomizationFee,
            AccessoriesFee = pricing.AccessoriesFee,
            TotalPrice = pricing.TotalPrice,
            DownPayment = pricing.DownPayment,
            RemainingBalance = pricing.RemainingBalance,
            ReservationStatus = ReservationStatuses.Pending
        };

        _db.Rentals.Add(rental);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Booking submitted. Please wait for the boutique to confirm your reservation.";
        return RedirectToAction(nameof(MyRentals));
    }

    // ----- Client: my bookings -----
    [HttpGet]
    public async Task<IActionResult> MyRentals()
    {
        var userId = _userManager.GetUserId(User);
        var rentals = await _db.Rentals
            .AsNoTracking()
            .Include(r => r.Suit)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.StartDate)
            .ToListAsync();
        return View(rentals);
    }

    // ----- Admin: dashboard -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Dashboard(string? search)
    {
        var query = _db.Rentals.AsNoTracking().Include(r => r.Suit).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => r.ClientName.Contains(search));

        ViewData["Search"] = search;
        return View(await query.OrderByDescending(r => r.StartDate).ToListAsync());
    }

    // ----- Admin: confirm reservation + notify client -----
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Confirm(int id)
    {
        var rental = await _db.Rentals.Include(r => r.Suit).FirstOrDefaultAsync(r => r.TransactionId == id);
        if (rental == null) return NotFound();

        if (rental.ReservationStatus == ReservationStatuses.Cancelled)
        {
            TempData["Error"] = $"Reservation #{rental.TransactionId} was cancelled and cannot be confirmed.";
        }
        else if (rental.ReservationStatus != ReservationStatuses.Confirmed)
        {
            rental.ReservationStatus = ReservationStatuses.Confirmed;
            _db.Notifications.Add(new Notification
            {
                RecipientUserId = rental.UserId,
                RelatedTransactionId = rental.TransactionId,
                Message = $"Your reservation #{rental.TransactionId} for {rental.Suit.SuitName} " +
                          $"({rental.StartDate:M/d/yy} - {rental.EndDate:M/d/yy}) has been confirmed.",
                CreatedAt = DateTime.Now,
                IsRead = false
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Reservation #{rental.TransactionId} confirmed and the client was notified.";
        }

        return RedirectToAction(nameof(Dashboard));
    }

    // ----- Admin: edit -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id, string? returnTo)
    {
        if (id == null) return NotFound();
        var rental = await _db.Rentals.AsNoTracking().Include(r => r.Suit).FirstOrDefaultAsync(r => r.TransactionId == id);
        if (rental == null) return NotFound();

        if (rental.IsCancelled)
        {
            TempData["Error"] = $"Reservation #{rental.TransactionId} was cancelled and can no longer be edited.";
            return RedirectAfterAdminAction(returnTo, rental.StartDate.ToString("yyyy-MM", CultureInfo.InvariantCulture), null);
        }

        return View("Form", new RentalFormViewModel
        {
            ReturnTo = returnTo,
            TransactionId = rental.TransactionId,
            SuitId = rental.SuitId,
            SuitName = rental.Suit.SuitName,
            SuitImagePath = rental.Suit.ImagePath,
            BasePrice = rental.Suit.BasePrice,
            StartDate = rental.StartDate,
            EndDate = rental.EndDate,
            Size = rental.Size,
            ChestCm = rental.ChestCm,
            WaistCm = rental.WaistCm,
            ShoulderCm = rental.ShoulderCm,
            ClientName = rental.ClientName,
            ContactDetails = rental.ContactDetails,
            Resizing = rental.ResizingFee > 0,
            CustomizationFee = rental.CustomizationFee,
            Accessories = rental.AccessoriesFee > 0,
            DownPayment = rental.DownPayment
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(RentalFormViewModel vm)
    {
        var rental = await _db.Rentals.FindAsync(vm.TransactionId);
        if (rental == null) return NotFound();

        if (rental.IsCancelled)
        {
            TempData["Error"] = $"Reservation #{rental.TransactionId} was cancelled and can no longer be edited.";
            return RedirectToAction(nameof(Dashboard));
        }

        var suit = await ValidateRentalAsync(vm, excludeTransactionId: vm.TransactionId);
        if (!ModelState.IsValid || suit == null) return View("Form", vm);

        var pricing = _pricing.Calculate(suit.BasePrice, vm.Resizing, vm.CustomizationFee, vm.Accessories, vm.DownPayment);

        // Payments already recorded on the Balances page (beyond the down payment) must survive an edit.
        var paidAfterDown = Math.Max(rental.TotalPrice - rental.DownPayment - rental.RemainingBalance, 0m);

        rental.SuitId = suit.SuitId;
        rental.ClientName = vm.ClientName.Trim();
        rental.ContactDetails = vm.ContactDetails;
        rental.StartDate = vm.StartDate!.Value.Date;
        rental.EndDate = vm.EndDate!.Value.Date;
        rental.Size = vm.Size!;
        rental.ChestCm = vm.Resizing ? Math.Round(vm.ChestCm!.Value, 1) : null;
        rental.WaistCm = vm.Resizing ? Math.Round(vm.WaistCm!.Value, 1) : null;
        rental.ShoulderCm = vm.Resizing ? Math.Round(vm.ShoulderCm!.Value, 1) : null;
        rental.ResizingFee = pricing.ResizingFee;
        rental.CustomizationFee = pricing.CustomizationFee;
        rental.AccessoriesFee = pricing.AccessoriesFee;
        rental.TotalPrice = pricing.TotalPrice;
        rental.DownPayment = pricing.DownPayment;
        rental.RemainingBalance = Math.Max(pricing.RemainingBalance - paidAfterDown, 0m);

        // If the edit leaves money owing, the suit cannot stay checked in.
        if (rental.RemainingBalance > 0 && rental.IsReturned)
        {
            rental.IsReturned = false;
            rental.ReturnedAt = null;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Reservation #{rental.TransactionId} was updated.";
        return RedirectAfterAdminAction(vm.ReturnTo, rental.StartDate.ToString("yyyy-MM", CultureInfo.InvariantCulture), null);
    }

    // ----- Admin: delete -----
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, string? returnTo, string? month, int? suitId)
    {
        var rental = await _db.Rentals.FindAsync(id);
        if (rental == null) return NotFound();

        _db.Rentals.Remove(rental);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Reservation #{id} was deleted. Its dates are available again.";
        return RedirectAfterAdminAction(returnTo, month, suitId);
    }

    // ----- Cancel a booking (client: their own, before it starts / admin: any) -----
    // The status becomes Cancelled, so AvailabilityService stops counting it and the dates reopen on the calendar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo, string? month, int? suitId)
    {
        var isAdmin = User.IsInRole("Admin");
        var result = await _reservations.CancelAsync(id, _userManager.GetUserId(User) ?? string.Empty, isAdmin);
        TempData[result.Success ? "Success" : "Error"] = result.Message;

        return isAdmin ? RedirectAfterAdminAction(returnTo, month, suitId) : RedirectToAction(nameof(MyRentals));
    }

    // ----- Admin: suit history (one history per month, per suit) -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SuitHistory(string? month, int? suitId)
    {
        var today = DateTime.Today;
        var selected = new DateTime(today.Year, today.Month, 1);
        if (!string.IsNullOrWhiteSpace(month) &&
            DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            selected = new DateTime(parsed.Year, parsed.Month, 1);

        // Pending requests are not transactions yet; only approved and cancelled ones are documented here.
        var history = _db.Rentals.AsNoTracking()
            .Where(r => r.ReservationStatus == ReservationStatuses.Confirmed
                     || r.ReservationStatus == ReservationStatuses.Cancelled);

        var starts = await history.Select(r => r.StartDate).ToListAsync();
        var months = starts
            .Select(d => new DateTime(d.Year, d.Month, 1))
            .Append(selected)
            .Distinct()
            .OrderByDescending(d => d)
            .Select(d => new MonthOption(d.ToString("yyyy-MM", CultureInfo.InvariantCulture), d.ToString("MMMM yyyy", CultureInfo.InvariantCulture)))
            .ToList();

        var next = selected.AddMonths(1);
        var query = history.Include(r => r.Suit).Where(r => r.StartDate >= selected && r.StartDate < next);
        if (suitId.HasValue) query = query.Where(r => r.SuitId == suitId.Value);

        var entries = await query.OrderBy(r => r.Suit.SuitName).ThenBy(r => r.StartDate).ToListAsync();

        return View(new SuitHistoryViewModel
        {
            SelectedMonth = selected.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            SelectedMonthLabel = selected.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
            SuitId = suitId,
            Months = months,
            Suits = await _db.Suits.AsNoTracking().OrderBy(s => s.SuitName).ToListAsync(),
            Groups = entries
                .GroupBy(r => r.SuitId)
                .Select(g => new SuitHistoryGroup { Suit = g.First().Suit, Entries = g.ToList() })
                .ToList()
        });
    }

    // ----- Admin: mark a suit In (back in inventory) or Out (with the client) -----
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetReturned(int id, bool returned, string? month, int? suitId)
    {
        var result = await _reservations.SetReturnedAsync(id, returned);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectAfterAdminAction("History", month, suitId);
    }

    private IActionResult RedirectAfterAdminAction(string? returnTo, string? month, int? suitId)
        => returnTo == "History"
            ? RedirectToAction(nameof(SuitHistory), new { month, suitId })
            : RedirectToAction(nameof(Dashboard));

    // ----- Admin: balances (APPROVED reservations only) -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Balances(string? search)
    {
        var query = _db.Rentals.AsNoTracking().Include(r => r.Suit)
            .Where(r => r.ReservationStatus == ReservationStatuses.Confirmed);

        query = string.IsNullOrWhiteSpace(search)
            ? query.Where(r => r.RemainingBalance > 0)
            : query.Where(r => r.ClientName.Contains(search));

        ViewData["Search"] = search;
        return View(await query.OrderBy(r => r.ClientName).ToListAsync());
    }

    // The admin enters how much the client just paid; that amount is SUBTRACTED from the remaining balance.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RecordPayment(int id, decimal amount, string? search)
    {
        var rental = await _db.Rentals.FindAsync(id);
        if (rental == null) return NotFound();

        amount = Math.Round(amount, 2);

        if (rental.ReservationStatus != ReservationStatuses.Confirmed)
            TempData["Error"] = $"Reservation #{id} has not been approved yet. Approve it on the dashboard first.";
        else if (amount <= 0)
            TempData["Error"] = "The payment amount must be greater than zero.";
        else if (rental.RemainingBalance <= 0)
            TempData["Error"] = $"Reservation #{id} is already fully paid.";
        else if (amount > rental.RemainingBalance)
            TempData["Error"] = $"The payment cannot exceed the remaining balance (\u20B1{rental.RemainingBalance:N2}).";
        else
        {
            rental.RemainingBalance -= amount;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Payment of \u20B1{amount:N2} recorded for reservation #{id}. New balance: \u20B1{rental.RemainingBalance:N2}.";
        }

        return RedirectToAction(nameof(Balances), new { search });
    }

    // ----- Shared validation (dates, buffer rule, down payment bounds) -----
    private async Task<Suit?> ValidateRentalAsync(RentalFormViewModel vm, int? excludeTransactionId)
    {
        var suit = await _db.Suits.AsNoTracking().FirstOrDefaultAsync(s => s.SuitId == vm.SuitId);
        if (suit == null)
        {
            ModelState.AddModelError(string.Empty, "The selected suit does not exist.");
            return null;
        }

        vm.SuitName = suit.SuitName;
        vm.SuitImagePath = suit.ImagePath;
        vm.BasePrice = suit.BasePrice;

        if (vm.StartDate.HasValue && vm.EndDate.HasValue)
        {
            var start = vm.StartDate.Value.Date;
            var end = vm.EndDate.Value.Date;

            if (end < start)
                ModelState.AddModelError(nameof(vm.EndDate), "End date cannot be earlier than the start date.");
            else
            {
                if (excludeTransactionId == null && start < DateTime.Today)
                    ModelState.AddModelError(nameof(vm.StartDate), "Start date cannot be in the past.");

                if (!await _availability.IsAvailableAsync(suit.SuitId, start, end, excludeTransactionId))
                    ModelState.AddModelError(nameof(vm.StartDate),
                        "These dates conflict with an existing booking. A 1-day buffer is required between bookings of the same suit.");
            }
        }

        if (vm.CustomizationFee >= 0)
        {
            var total = _pricing.CalculateTotal(suit.BasePrice, vm.Resizing, vm.CustomizationFee, vm.Accessories);
            var minDown = _pricing.MinimumDownPayment(total);
            if (vm.DownPayment < minDown)
                ModelState.AddModelError(nameof(vm.DownPayment), $"Down payment must be at least half of the total price (\u20B1{minDown:N2}).");
            else if (vm.DownPayment > total)
                ModelState.AddModelError(nameof(vm.DownPayment), $"Down payment cannot exceed the total price (\u20B1{total:N2}).");
        }

        return suit;
    }
}
