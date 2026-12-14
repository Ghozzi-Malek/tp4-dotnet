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
    private readonly IUserService _users;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals,
        IGenericRepository<Customer> customers, IUserService users, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _users = users;
        _logger = logger;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, string userId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return (false, "Film introuvable.");
        if (!movie.IsAvailable) return (false, "Ce film est déjà loué : il n'est plus disponible.");

        // Le client est créé ici s'il n'a pas pu l'être à l'inscription.
        int? customerId;
        try
        {
            customerId = await _users.EnsureCustomerAsync(userId);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Client introuvable ou non créé pour l'utilisateur {UserId}.", userId);
            return (false, "Votre fiche client n'a pas pu être créée. Réessayez dans quelques instants.");
        }
        if (customerId is null) return (false, "Compte utilisateur introuvable.");

        // 1re base : le film est réservé d'abord, car c'est RowVersion qui départage deux clients simultanés.
        movie.IsAvailable = false;
        try
        {
            await _movies.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Ce film vient d'être loué ou modifié par quelqu'un d'autre.");
        }

        // 2e base : en cas d'échec, la réservation est annulée (compensation).
        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId.Value,
                RentedAt = DateTime.UtcNow
            });
            await _rentals.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Location du film {MovieId} non enregistrée, réservation annulée.", movieId);
            movie.IsAvailable = true;
            await _movies.SaveChangesAsync();
            return (false, "La location n'a pas pu être enregistrée.");
        }
    }

    // Renvoie null si la location n'existe pas ou n'appartient pas à l'utilisateur : le contrôleur répond
    // 404 dans les deux cas, pour ne pas révéler quels identifiants existent.
    public async Task<RentalDetailsVm?> GetRentalAsync(int id, string userId)
    {
        var rental = await _rentals.Query().AsNoTracking()
            .Include(rental => rental.Customer)
            .FirstOrDefaultAsync(rental => rental.Id == id && rental.Customer!.UserId == userId);
        if (rental is null) return null;

        var names = await GetMovieNamesAsync([rental.MovieId]);
        return new RentalDetailsVm
        {
            RentalId = rental.Id,
            MovieName = NameOf(names, rental.MovieId),
            CustomerName = rental.Customer!.Name,
            RentedAt = rental.RentedAt
        };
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
