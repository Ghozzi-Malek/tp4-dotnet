using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

// Cette liste contient les noms et e-mails des clients : elle est réservée à l'administrateur.
[Authorize(Roles = Roles.Admin)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;

    public CustomerController(ICustomerService customers) => _customers = customers;

    public async Task<IActionResult> Index() => View(await _customers.GetAllWithMembershipAsync());

    public async Task<IActionResult> IndexSelect() => View(await _customers.GetListAsync());

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        // [Required] est sans effet sur un int non nullable : un abonnement vide, absent ou inconnu
        // est détecté ici, avant que la clé étrangère ne provoque une erreur 500.
        if (!await _customers.MembershipExistsAsync(customer.MembershipTypeId))
        {
            ModelState.Remove(nameof(Customer.MembershipTypeId));
            ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Veuillez sélectionner un type d'abonnement valide.");
        }

        if (!ModelState.IsValid)
        {
            await LoadMembershipsAsync();
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToList();
            return View(customer);
        }

        await _customers.CreateAsync(customer);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        ViewBag.Memberships = new SelectList(await _customers.GetMembershipsAsync(), "Id", "Name");
    }
}
