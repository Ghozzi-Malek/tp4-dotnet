using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(customer => customer.Id == customerId))
            return (false, "Client introuvable.");

        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return (false, "Film introuvable.");
        if (!movie.IsAvailable) return (false, "Ce film n'est plus disponible.");

        // 1re base : le film est réservé d'abord, car c'est RowVersion qui départage deux clients simultanés.
        movie.IsAvailable = false;
        try
        {
            await _movies.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Ce film vient d'être loué ou modifié par quelqu'un d'autre. Rechargez la page.");
        }

        // 2e base : en cas d'échec, la réservation est annulée (compensation).
        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentals.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException)
        {
            movie.IsAvailable = true;
            await _movies.SaveChangesAsync();
            return (false, "La location n'a pas pu être enregistrée.");
        }
    }

    public Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
        => ToHistoryAsync(RentalsOf(customerId));

    // Requête 9.
    public Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
        => ToHistoryAsync(RentalsOf(customerId).Take(n));

    // Requête 10 : le classement se fait dans la base de location, les titres viennent ensuite du catalogue.
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var ranking = await _rentals.Query()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.MovieId)
            .Take(top)
            .ToListAsync();

        var names = await GetMovieNamesAsync(ranking.Select(item => item.MovieId));
        return ranking
            .Select(item => new MostRentedMovieVm
            {
                MovieName = NameOf(names, item.MovieId),
                RentalCount = item.Count
            })
            .ToList();
    }

    // Requête 11 : les deux tables sont dans deux bases, les identifiants loués passent donc par la mémoire.
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync();

        return await _movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => !rentedIds.Contains(movie.Id))
            .OrderBy(movie => movie.Name)
            .ToListAsync();
    }

    // Requête 12 : les clients sans location comptent pour 0. Le type double? évite une exception sans client.
    public async Task<double> GetAverageRentalsPerCustomerAsync()
        => await _customers.Query().AverageAsync(customer => (double?)customer.Rentals.Count()) ?? 0;

    private IQueryable<Rental> RentalsOf(int customerId)
        => _rentals.Query().AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt);

    // Une requête par base, quel que soit le nombre de locations (pas de N+1).
    private async Task<List<RentalHistoryItemVm>> ToHistoryAsync(IQueryable<Rental> query)
    {
        var rentals = await query.ToListAsync();
        var names = await GetMovieNamesAsync(rentals.Select(rental => rental.MovieId));
        return rentals
            .Select(rental => new RentalHistoryItemVm
            {
                RentalId = rental.Id,
                MovieName = NameOf(names, rental.MovieId),
                RentedAt = rental.RentedAt
            })
            .ToList();
    }

    private Task<Dictionary<int, string>> GetMovieNamesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        return _movies.Query()
            .Where(movie => ids.Contains(movie.Id))
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);
    }

    // Aucune clé étrangère entre les deux bases : un film loué a pu être supprimé du catalogue.
    private static string NameOf(Dictionary<int, string> names, int movieId)
        => names.GetValueOrDefault(movieId, $"Film supprimé (n° {movieId})");
}
