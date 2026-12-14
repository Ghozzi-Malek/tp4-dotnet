namespace MovieRental.ViewModels;

public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public string MovieName { get; set; } = "";
    public DateTime RentedAt { get; set; }
}
