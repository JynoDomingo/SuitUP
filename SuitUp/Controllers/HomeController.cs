using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuitUp.Data;
using SuitUp.Models;

namespace SuitUp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    // Landing page: shows the first suits of the catalog straight from the database.
    public async Task<IActionResult> Index()
    {
        var featured = await _db.Suits.AsNoTracking().OrderBy(s => s.SuitName).Take(6).ToListAsync();
        return View(featured);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
