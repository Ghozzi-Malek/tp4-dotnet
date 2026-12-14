using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface ICustomerService
{
    Task<List<Customer>> GetAllWithMembershipAsync();
    Task<List<CustomerListItemViewModel>> GetListAsync();
    Task<List<MembershipType>> GetMembershipsAsync();
    Task<bool> MembershipExistsAsync(int membershipTypeId);
    Task CreateAsync(Customer customer);
}
