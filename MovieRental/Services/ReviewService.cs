using MongoDB.Driver;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;

    public ReviewService(IReviewRepository reviews) => _reviews = reviews;

    public async Task<MovieDetailsViewModel> GetDetailsAsync(Movie movie)
    {
        var model = new MovieDetailsViewModel { Movie = movie };
        try
        {
            model.Reviews = await _reviews.GetByMovieAsync(movie.Id);
            model.AverageRating = await _reviews.GetAverageRatingAsync(movie.Id);
        }
        catch (Exception exception) when (exception is MongoException or TimeoutException)
        {
            // Le catalogue reste consultable même si MongoDB est arrêté.
            model.ReviewsAvailable = false;
        }
        return model;
    }

    public async Task<bool> AddAsync(MovieReview review)
    {
        try
        {
            await _reviews.InsertAsync(review);
            return true;
        }
        catch (Exception exception) when (exception is MongoException or TimeoutException)
        {
            return false;
        }
    }
}
