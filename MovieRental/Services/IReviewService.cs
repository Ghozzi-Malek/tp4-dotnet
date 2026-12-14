using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IReviewService
{
    Task<MovieDetailsViewModel> GetDetailsAsync(Movie movie);
    Task<bool> AddAsync(MovieReview review);
}
