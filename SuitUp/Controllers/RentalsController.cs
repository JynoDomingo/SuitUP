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
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalsController(ApplicationDbContext db, IPricingService pricing,
        IAvailabilityService availability, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _pricing = pricing;
        _availability = availability;
        _userManager = userManager;
    }

    // ----- Calendar data (public, dates only) -----
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> BlockedDates(int suitId, int? exclude)
    {
        var ranges = await _availability.GetBlockedRangesAsync(suitId, exclude);
        return Json(ranges.Select(r => new { from = r.From.ToString("yyyy-MM-dd"), to = r.To.ToString("yyyy-MM-dd") }));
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
            ContactDetails = user?.PhoneNumber ?? string.Empty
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

        if (rental.ReservationStatus != ReservationStatuses.Confirmed)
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
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var rental = await _db.Rentals.AsNoTracking().Include(r => r.Suit).FirstOrDefaultAsync(r => r.TransactionId == id);
        if (rental == null) return NotFound();

        return View("Form", new RentalFormViewModel
        {
            TransactionId = rental.TransactionId,
            SuitId = rental.SuitId,
            SuitName = rental.Suit.SuitName,
            SuitImagePath = rental.Suit.ImagePath,
            BasePrice = rental.Suit.BasePrice,
            StartDate = rental.StartDate,
            EndDate = rental.EndDate,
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

        var suit = await ValidateRentalAsync(vm, excludeTransactionId: vm.TransactionId);
        if (!ModelState.IsValid || suit == null) return View("Form", vm);

        var pricing = _pricing.Calculate(suit.BasePrice, vm.Resizing, vm.CustomizationFee, vm.Accessories, vm.DownPayment);

        rental.SuitId = suit.SuitId;
        rental.ClientName = vm.ClientName.Trim();
        rental.ContactDetails = vm.ContactDetails;
        rental.StartDate = vm.StartDate!.Value.Date;
        rental.EndDate = vm.EndDate!.Value.Date;
        rental.ResizingFee = pricing.ResizingFee;
        rental.CustomizationFee = pricing.CustomizationFee;
        rental.AccessoriesFee = pricing.AccessoriesFee;
        rental.TotalPrice = pricing.TotalPrice;
        rental.DownPayment = pricing.DownPayment;
        rental.RemainingBalance = pricing.RemainingBalance;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Reservation #{rental.TransactionId} was updated.";
        return RedirectToAction(nameof(Dashboard));
    }

    // ----- Admin: delete -----
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var rental = await _db.Rentals.FindAsync(id);
        if (rental == null) return NotFound();

        _db.Rentals.Remove(rental);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Reservation #{id} was deleted.";
        return RedirectToAction(nameof(Dashboard));
    }

    // ----- Admin: balance re-evaluation (search by full name) -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Balances(string? search)
    {
        var query = _db.Rentals.AsNoTracking().Include(r => r.Suit).AsQueryable();
        query = string.IsNullOrWhiteSpace(search)
            ? query.Where(r => r.RemainingBalance > 0)
            : query.Where(r => r.ClientName.Contains(search));

        ViewData["Search"] = search;
        return View(await query.OrderBy(r => r.ClientName).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateBalance(int id, decimal newBalance, string? search)
    {
        var rental = await _db.Rentals.FindAsync(id);
        if (rental == null) return NotFound();

        if (newBalance < 0 || newBalance > rental.TotalPrice)
        {
            TempData["Error"] = $"Balance must be between 0 and the total price (\u20B1{rental.TotalPrice:N2}).";
        }
        else
        {
            rental.RemainingBalance = newBalance;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Balance for reservation #{id} updated.";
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
            if (vm.DownPayment > total)
                ModelState.AddModelError(nameof(vm.DownPayment), $"Down payment cannot exceed the total price (\u20B1{total:N2}).");
        }

        return suit;
    }
}
