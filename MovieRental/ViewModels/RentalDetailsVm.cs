namespace MovieRental.ViewModels;

public class RentalDetailsVm
{
    public int RentalId { get; set; }
    public string MovieName { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateTime RentedAt { get; set; }
}
