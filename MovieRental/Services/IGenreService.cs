using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> RenameAsync(Guid id, string name);
    Task<bool> DeleteAsync(Guid id);

    // I.5 : requêtes 6 et 8
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}
