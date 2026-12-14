using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

// Réservé à l'administrateur par défaut : seules les actions [AllowAnonymous] sont publiques,
// une nouvelle action est donc protégée même si on oublie de le préciser.
[Route("Movie")]
[Authorize(Roles = Roles.Admin)]
public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;
    private readonly IReviewService _reviews;

    public MovieController(IMovieService movies, IGenreService genres, IRentalService rentals, IReviewService reviews)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _reviews = reviews;
    }

    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string sortOrder = "name_asc", int page = 1, int pageSize = 5)
    {
        var result = await _movies.GetPageAsync(sortOrder, page, pageSize);

        ViewData["SortOrder"] = sortOrder;
        ViewData["Page"] = result.Page;
        ViewData["PageSize"] = result.PageSize;
        ViewData["TotalPages"] = result.TotalPages;
        ViewData["NameSort"] = sortOrder == "name_asc" ? "name_desc" : "name_asc";
        ViewData["GenreSort"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";

        return View(result.Items);
    }

    // Sans genre : tous les films disponibles. Avec un genre : tous ses films,
    // ou seulement les disponibles, triés et paginés par la base (requête 4).
    [AllowAnonymous]
    [HttpGet("ByGenre")]
    public async Task<IActionResult> ByGenre(Guid? genreId, bool onlyAvailable = false, string sortOrder = "name_asc", int page = 1)
    {
        var model = new PagedResult<Movie> { Page = 1, PageSize = 5 };
        if (genreId is null)
        {
            model.Items = await _movies.GetAvailableAsync();
        }
        else if (onlyAvailable)
        {
            model = await _movies.GetAvailableByGenreAsync(genreId.Value, sortOrder, page, pageSize: 5);
        }
        else
        {
            model.Items = await _movies.GetByGenreAsync(genreId.Value);
        }

        await PopulateGenresAsync(genreId ?? default);
        ViewData["GenreId"] = genreId;
        ViewData["OnlyAvailable"] = onlyAvailable;
        ViewData["SortOrder"] = sortOrder;
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet("Search")]
    public async Task<IActionResult> Search(string? keyword, Guid? genreId, bool onlyAvailable = false)
    {
        await PopulateGenresAsync(genreId ?? default);
        ViewData["Keyword"] = keyword;
        ViewData["OnlyAvailable"] = onlyAvailable;
        return View(await _movies.SearchAsync(keyword, genreId, onlyAvailable));
    }

    [AllowAnonymous]
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        return movie is null ? NotFound() : View(await _reviews.GetDetailsAsync(movie));
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await PopulateGenresAsync();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return NotFound();
        await PopulateGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable,RowVersion")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        if (!await _movies.UpdateAsync(movie))
        {
            ModelState.AddModelError("", "Ce film a été modifié ou supprimé entre-temps. Rechargez la page avant de recommencer.");
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await _movies.DeleteAsync(id)) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)}")]
    [HttpGet("released/{year:int:length(4)}")]
    public IActionResult ByRelease(int year, int? month)
        => Content(month.HasValue
            ? $"Movies released in {month:D2}/{year}"
            : $"Movies released in {year}");

    [AllowAnonymous]
    [HttpGet("CustomerDetails/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        var customer = GetCustomers().FirstOrDefault(item => item.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }

    [AllowAnonymous]
    [HttpGet("ViewModel")]
    public async Task<IActionResult> ViewModelExample()
    {
        var movie = (await _movies.GetAllSortedAsync()).FirstOrDefault();

        if (movie is null)
        {
            movie = new Movie { Id = 1, Name = "No movie in database" };
        }

        var model = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = GetCustomers()
        };
        return View(model);
    }

    [HttpPost("Rent/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        if (!result.Success)
        {
            TempData["RentalError"] = result.Error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [AllowAnonymous]
    [HttpPost("Review/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, int rating, string? comment, string? language, string? tags, bool spoiler)
    {
        // MongoDB n'a pas de clé étrangère vers le catalogue : c'est à l'application de vérifier le film.
        if (await _movies.GetByIdAsync(id) is null) return NotFound();

        if (rating < 1 || rating > 5)
        {
            TempData["ReviewError"] = "La note doit être comprise entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var review = new MovieReview
        {
            MovieId = id,
            Rating = rating,
            Comment = comment ?? "",
            Language = language,
            Spoiler = spoiler,
            Tags = (tags ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
        if (!await _reviews.AddAsync(review))
        {
            TempData["ReviewError"] = "L'avis n'a pas pu être enregistré : le service des avis est indisponible.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // [Required] est sans effet sur un Guid non nullable : un genre vide, absent ou inconnu
    // est détecté ici, avant que la clé étrangère ne provoque une erreur 500.
    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (await _genres.ExistsAsync(genreId)) return;
        ModelState.Remove(nameof(Movie.GenreId));
        ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez sélectionner un genre valide.");
    }

    private async Task PopulateGenresAsync(Guid selectedGenreId = default)
    {
        ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), "Id", "Name", selectedGenreId);
    }

    private static List<Customer> GetCustomers()
        => new()
        {
            new Customer { Id = 1, Name = "Ahmed" },
            new Customer { Id = 2, Name = "Meriem" },
            new Customer { Id = 3, Name = "Yassine" }
        };
}
