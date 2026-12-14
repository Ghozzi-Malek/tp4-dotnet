using MovieRental.Data;

namespace MovieRental.Repositories;

// Le conteneur ne connaît que CatalogDbContext et RentalDbContext, jamais DbContext :
// chaque repository dérivé fixe donc le contexte auquel appartient son entité.
public class CatalogRepository<T> : GenericRepository<T> where T : class
{
    public CatalogRepository(CatalogDbContext context) : base(context)
    {
    }
}
