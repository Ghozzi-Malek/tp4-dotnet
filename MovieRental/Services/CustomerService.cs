using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> memberships,
        ILogger<CustomerService> logger)
    {
        _customers = customers;
        _memberships = memberships;
        _logger = logger;
    }

    // Méthode 1 : Include charge les entités complètes (toutes les colonnes des deux tables).
    public Task<List<Customer>> GetAllWithMembershipAsync()
    {
        var query = _customers.Query()
            .AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name);
        _logger.LogInformation("SQL avec Include :\n{Sql}", query.ToQueryString());
        return query.ToListAsync();
    }

    // Méthode 2 : Select ne charge que les colonnes affichées. Aucune entité n'est matérialisée,
    // donc rien n'est suivi par le contexte et AsNoTracking() est inutile ici.
    public Task<List<CustomerListItemViewModel>> GetListAsync()
    {
        var query = _customers.Query()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerListItemViewModel
            {
                Name = customer.Name,
                Email = customer.Email,
                MembershipName = customer.MembershipType!.Name,
                DiscountPercent = customer.MembershipType.DiscountPercent
            });
        _logger.LogInformation("SQL avec Select :\n{Sql}", query.ToQueryString());
        return query.ToListAsync();
    }

    public Task<List<MembershipType>> GetMembershipsAsync() => _memberships.GetAllAsync();

    public Task<bool> MembershipExistsAsync(int membershipTypeId)
        => _memberships.Query().AnyAsync(membership => membership.Id == membershipTypeId);

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _customers.SaveChangesAsync();
    }
}
