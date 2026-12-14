using MovieRental.Data;

namespace MovieRental.Repositories;

public class RentalRepository<T> : GenericRepository<T> where T : class
{
    public RentalRepository(RentalDbContext context) : base(context)
    {
    }
}
