using Microsoft.AspNetCore.Mvc;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

// Page de démonstration des requêtes LINQ du TP4 qui n'ont pas d'écran dédié.
public class LinqController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;

    public LinqController(IMovieService movies, IGenreService genres, IRentalService rentals)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index()
    {
        // Les deux versions de la requête 4 : le SQL de chacune est écrit dans la console.
        var genre = (await _genres.GetMovieCountByGenreAsync()).FirstOrDefault();
        if (genre is not null)
        {
            await _movies.GetAvailableByGenreAsync(genre.GenreId, "name_asc", page: 1, pageSize: 5);
            await _movies.GetAvailableByGenreTooEarlyAsync(genre.GenreId, "name_asc", page: 1, pageSize: 5);
        }

        return View(new LinqViewModel
        {
            SortedMovies = await _movies.GetAllSortedAsync(),
            MovieList = await _movies.GetMovieListAsync(),
            MostRentedMovies = await _rentals.GetMostRentedMoviesAsync(top: 3),
            NeverRentedMovies = await _rentals.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
        });
    }
}
