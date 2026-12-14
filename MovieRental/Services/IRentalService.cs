using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IRentalService
{
    Task<(bool Success, string? Error)> RentAsync(int movieId, string userId);
    Task<RentalDetailsVm?> GetRentalAsync(int id, string userId);

    // I.6
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    // I.5 : requêtes 9 à 12
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}
