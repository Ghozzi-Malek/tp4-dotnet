using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    private readonly DbContext _context;
    private readonly DbSet<T> _set;

    public GenericRepository(DbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => _set.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id) => await _set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => _set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);

    public IQueryable<T> Query() => _set;

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
