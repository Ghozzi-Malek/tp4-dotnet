using MovieRental.Models;

namespace MovieRental.ViewModels;

public class LinqViewModel
{
    public List<Movie> SortedMovies { get; set; } = [];
    public List<MovieListItemVm> MovieList { get; set; } = [];
    public List<RentalHistoryItemVm> LastRentals { get; set; } = [];
    public List<MostRentedMovieVm> MostRentedMovies { get; set; } = [];
    public List<Movie> NeverRentedMovies { get; set; } = [];
    public double AverageRentalsPerCustomer { get; set; }
}
