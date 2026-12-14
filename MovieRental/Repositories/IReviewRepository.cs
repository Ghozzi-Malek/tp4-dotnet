using MovieRental.Models;

namespace MovieRental.Repositories;

// N'hérite pas d'IGenericRepository<T> : MongoDB n'a ni suivi des entités ni SaveChanges,
// et un avis est ajouté puis lu, jamais modifié.
public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieAsync(int movieId);
    Task InsertAsync(MovieReview review);
    Task<double> GetAverageRatingAsync(int movieId);
}
