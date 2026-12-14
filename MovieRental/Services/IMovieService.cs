using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetByIdAsync(int id);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(Movie movie);
    Task<bool> DeleteAsync(int id);

    // I.4 : requêtes 1 et 3, 2, 4
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAllSortedAsync();
    Task<PagedResult<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<PagedResult<Movie>> GetAvailableByGenreTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<List<Movie>> GetAvailableAsync();

    // I.5 : requêtes 5 et 7
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
}
