namespace MovieRental.ViewModels;

public class GenreMovieCountVm
{
    public Guid GenreId { get; set; }
    public string GenreName { get; set; } = "";
    public int MovieCount { get; set; }
}
