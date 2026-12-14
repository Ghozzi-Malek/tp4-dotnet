using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IUserService
{
    Task<List<UserListItemVm>> GetUsersAsync();
    Task<int?> GetCustomerIdAsync(string userId);
    Task<int?> EnsureCustomerAsync(string userId, string? name = null);
}
