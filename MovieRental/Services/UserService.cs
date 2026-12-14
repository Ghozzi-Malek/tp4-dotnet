using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class UserService : IUserService
{
    private const int StandardMembershipTypeId = 1;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IGenericRepository<Customer> _customers;

    public UserService(UserManager<ApplicationUser> userManager, IGenericRepository<Customer> customers)
    {
        _userManager = userManager;
        _customers = customers;
    }

    public Task<List<UserListItemVm>> GetUsersAsync()
        => _userManager.Users
            .OrderBy(user => user.Email)
            .Select(user => new UserListItemVm { Email = user.Email ?? "", City = user.City })
            .ToListAsync();

    public Task<int?> GetCustomerIdAsync(string userId)
        => _userManager.Users
            .Where(user => user.Id == userId)
            .Select(user => user.CustomerId)
            .FirstOrDefaultAsync();

    // Renvoie le client de l'utilisateur, en le créant s'il n'existe pas encore (null si le compte n'existe plus).
    // Les deux bases ne partagent pas de transaction : la méthode peut donc être rappelée sans risque.
    // Customer.UserId permet de retrouver un client déjà créé dont l'identifiant n'a pas été enregistré.
    public async Task<int?> EnsureCustomerAsync(string userId, string? name = null)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return null;

        var customer = await _customers.Query().FirstOrDefaultAsync(item => item.UserId == userId);
        if (customer is null)
        {
            customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(name) ? user.Email ?? "" : name.Trim(),
                Email = user.Email,
                MembershipTypeId = StandardMembershipTypeId,
                UserId = userId
            };
            await _customers.AddAsync(customer);
            await _customers.SaveChangesAsync();
        }

        if (user.CustomerId != customer.Id)
        {
            user.CustomerId = customer.Id;
            await _userManager.UpdateAsync(user);
        }
        return customer.Id;
    }
}
