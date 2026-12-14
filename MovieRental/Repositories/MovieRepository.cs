using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MovieRepository : CatalogRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context)
    {
    }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId)
        => Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .ToListAsync();

    public Task<List<Movie>> GetAvailableAsync()
        => Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .ToListAsync();
}
