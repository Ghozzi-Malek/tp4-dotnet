using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly ILogger<MovieService> _logger;

    public MovieService(IMovieRepository movies, ILogger<MovieService> logger)
    {
        _movies = movies;
        _logger = logger;
    }

    public async Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize)
    {
        var query = _movies.Query().AsNoTracking().Include(movie => movie.Genre);
        var result = await CreatePageAsync(query, page, pageSize);
        result.Items = await Paginate(Sort(query, sortOrder), result).ToListAsync();
        return result;
    }

    public Task<Movie?> GetByIdAsync(int id)
        => _movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .FirstOrDefaultAsync(movie => movie.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movies.AddAsync(movie);
        await _movies.SaveChangesAsync();
    }

    // Renvoie false si le film a été modifié ou supprimé entre-temps (RowVersion différent).
    public async Task<bool> UpdateAsync(Movie movie)
    {
        _movies.Update(movie);
        try
        {
            await _movies.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return false;
        _movies.Remove(movie);
        try
        {
            await _movies.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Le film a été loué, modifié ou supprimé entre la lecture et la suppression.
            return false;
        }
    }

    // Requêtes 1 et 3 : films du genre choisi par l'utilisateur, retrouvés par GenreId.
    public Task<List<Movie>> GetByGenreAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // Requête 2 : tous les films par nom, puis par genre.
    public Task<List<Movie>> GetAllSortedAsync()
        => _movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync();

    // Requête 4 : films disponibles d'un genre, avec tri et pagination exécutés par la base.
    public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var query = _movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId && movie.IsAvailable);

        var result = await CreatePageAsync(query, page, pageSize);
        var pageQuery = Paginate(Sort(query, sortOrder), result);
        _logger.LogInformation("Requête 4, SQL généré :\n{Sql}", pageQuery.ToQueryString());
        result.Items = await pageQuery.ToListAsync();
        return result;
    }

    // Version volontairement incorrecte de la requête 4 (comparaison demandée en I.5) : ToListAsync()
    // exécute la requête tout de suite, donc toute la table est chargée puis filtrée en mémoire.
    public async Task<PagedResult<Movie>> GetAvailableByGenreTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var query = _movies.Query().AsNoTracking().Include(movie => movie.Genre);
        _logger.LogInformation("Requête 4 avec ToList() trop tôt, SQL généré :\n{Sql}", query.ToQueryString());
        var allMovies = await query.ToListAsync();

        var matches = allMovies.Where(movie => movie.GenreId == genreId && movie.IsAvailable).ToList();
        var result = new PagedResult<Movie> { Page = page, PageSize = pageSize, TotalCount = matches.Count };
        result.Items = Paginate(Sort(matches.AsQueryable(), sortOrder), result).ToList();
        return result;
    }

    public Task<List<Movie>> GetAvailableAsync() => _movies.GetAvailableAsync();

    // Requête 5 : projection, l'entité Movie n'est ni chargée ni exposée.
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => _movies.Query()
            .OrderBy(movie => movie.Name)
            .Select(movie => new MovieListItemVm
            {
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync();

    // Requête 7 : chaque filtre renseigné ajoute un Where ; une seule requête SQL part à la fin.
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query().AsNoTracking().Include(movie => movie.Genre);

        // ToLower() des deux côtés rend la recherche insensible à la casse. Limite de SQLite : sa fonction
        // lower() ne convertit que les lettres ASCII, « É » et « é » restent donc différents.
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowered = keyword.Trim().ToLower();
            query = query.Where(movie => movie.Name.ToLower().Contains(lowered));
        }
        if (genreId.HasValue)
        {
            query = query.Where(movie => movie.GenreId == genreId.Value);
        }
        if (onlyAvailable)
        {
            query = query.Where(movie => movie.IsAvailable);
        }

        return query.OrderBy(movie => movie.Name).ToListAsync();
    }

    private static async Task<PagedResult<Movie>> CreatePageAsync(IQueryable<Movie> query, int page, int pageSize)
    {
        var result = new PagedResult<Movie>
        {
            PageSize = pageSize < 1 ? 5 : pageSize,
            TotalCount = await query.CountAsync()
        };
        result.Page = Math.Clamp(page, 1, result.TotalPages);
        return result;
    }

    private static IQueryable<Movie> Paginate(IQueryable<Movie> query, PagedResult<Movie> result)
        => query.Skip((result.Page - 1) * result.PageSize).Take(result.PageSize);

    // L'Id départage les ex æquo : sans ordre total, un film pourrait apparaître sur deux pages.
    private static IQueryable<Movie> Sort(IQueryable<Movie> query, string? sortOrder)
        => (sortOrder switch
        {
            "name_desc" => query.OrderByDescending(movie => movie.Name),
            "genre_asc" => query.OrderBy(movie => movie.Genre!.Name),
            "genre_desc" => query.OrderByDescending(movie => movie.Genre!.Name),
            _ => query.OrderBy(movie => movie.Name)
        }).ThenBy(movie => movie.Id);
}
