using System.Linq.Expressions;

namespace MovieRental.Repositories;

public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);

    // Point de départ des requêtes LINQ composées dans les services.
    IQueryable<T> Query();

    // Le repository n'enregistre jamais de lui-même : c'est le service qui décide quand valider.
    Task SaveChangesAsync();
}
