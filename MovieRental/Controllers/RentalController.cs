using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly IUserService _users;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, IUserService users, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _users = users;
        _userManager = userManager;
    }

    // [Authorize] garantit que l'utilisateur est connecté, GetUserId ne renvoie donc pas null.
    private string CurrentUserId => _userManager.GetUserId(User)!;

    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var result = await _rentals.RentAsync(movieId, CurrentUserId);
        if (!result.Success)
        {
            TempData["RentalError"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> MesLocations()
    {
        // Aucun client tant que l'utilisateur n'a rien loué et que sa création à l'inscription a échoué.
        var customerId = await _users.GetCustomerIdAsync(CurrentUserId);
        return View(customerId is null ? [] : await _rentals.GetRentalHistoryAsync(customerId.Value));
    }

    public async Task<IActionResult> Details(int id)
    {
        var rental = await _rentals.GetRentalAsync(id, CurrentUserId);
        return rental is null ? NotFound() : View(rental);
    }
}
