using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies)
    {
        _genres = genres;
        _movies = movies;
    }

    public Task<List<Genre>> GetAllAsync()
        => _genres.Query().AsNoTracking().OrderBy(genre => genre.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) => _genres.GetByIdAsync(id);

    public Task<bool> ExistsAsync(Guid id) => _genres.Query().AnyAsync(genre => genre.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _genres.SaveChangesAsync();
    }

    public async Task<bool> RenameAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return false;
        genre.Name = name;
        await _genres.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        if (!await CanDeleteGenreAsync(id)) return false;
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return false;
        _genres.Remove(genre);
        try
        {
            await _genres.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Un film a été ajouté à ce genre après la vérification : la clé étrangère (Restrict) bloque.
            return false;
        }
    }

    // Requête 6 : DefaultIfEmpty produit un LEFT JOIN, ce qui conserve les genres sans film (effectif 0).
    public Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync()
        => _genres.Query()
            .SelectMany(genre => genre.Movies.DefaultIfEmpty(),
                (genre, movie) => new { genre.Id, genre.Name, HasMovie = movie != null })
            .GroupBy(row => new { row.Id, row.Name })
            .Select(group => new GenreMovieCountVm
            {
                GenreId = group.Key.Id,
                GenreName = group.Key.Name,
                MovieCount = group.Count(row => row.HasMovie)
            })
            .OrderByDescending(item => item.MovieCount)
            .ThenBy(item => item.GenreName)
            .ToListAsync();

    // Requête 8. Équivalent avec All : AllAsync(movie => movie.GenreId != genreId).
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        => !await _movies.Query().AnyAsync(movie => movie.GenreId == genreId);
}
