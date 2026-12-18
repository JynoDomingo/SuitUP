using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuitUp.Data;
using SuitUp.Models;
using SuitUp.ViewModels;

namespace SuitUp.Controllers;

public class SuitsController : Controller
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
    private const long MaxImageBytes = 2 * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public SuitsController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // ----- Public catalog (Guest / Client / Admin) -----
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Suits.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.SuitName.Contains(search));

        ViewData["Search"] = search;
        return View(await query.OrderBy(s => s.SuitName).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var suit = await _db.Suits.AsNoTracking().FirstOrDefaultAsync(s => s.SuitId == id);
        return suit == null ? NotFound() : View(suit);
    }

    // ----- Admin: Create -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View("Form", new SuitFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(SuitFormViewModel vm)
    {
        ValidateImage(vm.ImageFile, required: true);
        if (!ModelState.IsValid) return View("Form", vm);

        var suit = new Suit
        {
            SuitName = vm.SuitName.Trim(),
            BasePrice = vm.BasePrice,
            ImagePath = await SaveImageAsync(vm.ImageFile!)
        };
        _db.Suits.Add(suit);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"'{suit.SuitName}' was added to the catalog.";
        return RedirectToAction(nameof(Index));
    }

    // ----- Admin: Edit -----
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var suit = await _db.Suits.AsNoTracking().FirstOrDefaultAsync(s => s.SuitId == id);
        if (suit == null) return NotFound();

        return View("Form", new SuitFormViewModel
        {
            SuitId = suit.SuitId,
            SuitName = suit.SuitName,
            BasePrice = suit.BasePrice,
            ExistingImagePath = suit.ImagePath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(SuitFormViewModel vm)
    {
        ValidateImage(vm.ImageFile, required: false);
        if (!ModelState.IsValid) return View("Form", vm);

        var suit = await _db.Suits.FindAsync(vm.SuitId);
        if (suit == null) return NotFound();

        suit.SuitName = vm.SuitName.Trim();
        suit.BasePrice = vm.BasePrice;

        if (vm.ImageFile != null && vm.ImageFile.Length > 0)
        {
            var newPath = await SaveImageAsync(vm.ImageFile);
            DeleteImage(suit.ImagePath);
            suit.ImagePath = newPath;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"'{suit.SuitName}' was updated.";
        return RedirectToAction(nameof(Index));
    }

    // ----- Admin: Delete -----
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var suit = await _db.Suits.FindAsync(id);
        if (suit == null) return NotFound();

        if (await _db.Rentals.AnyAsync(r => r.SuitId == id))
        {
            TempData["Error"] = "This suit has rental records and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        DeleteImage(suit.ImagePath);
        _db.Suits.Remove(suit);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"'{suit.SuitName}' was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ----- Image helpers -----
    private void ValidateImage(IFormFile? file, bool required)
    {
        if (file == null || file.Length == 0)
        {
            if (required) ModelState.AddModelError(nameof(SuitFormViewModel.ImageFile), "Please upload a suit image (JPG or PNG).");
            return;
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            ModelState.AddModelError(nameof(SuitFormViewModel.ImageFile), "Unsupported image format. Only JPG and PNG are allowed.");
        if (file.Length > MaxImageBytes)
            ModelState.AddModelError(nameof(SuitFormViewModel.ImageFile), "Image must be 2 MB or smaller.");
    }

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var folder = Path.Combine(_env.WebRootPath, "images", "suits");
        Directory.CreateDirectory(folder);

        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/images/suits/{fileName}";
    }

    private void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var full = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
}
