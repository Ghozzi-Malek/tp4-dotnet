using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UserManagementController : Controller
{
    private readonly IUserService _users;

    public UserManagementController(IUserService users) => _users = users;

    public async Task<IActionResult> Index() => View(await _users.GetUsersAsync());
}
