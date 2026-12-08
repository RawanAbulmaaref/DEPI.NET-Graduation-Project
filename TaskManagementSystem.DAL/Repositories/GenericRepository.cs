using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;

namespace TaskManagementSystem.DAL.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _set;

    public GenericRepository(AppDbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(params object[] keyValues)
        => await _set.FindAsync(keyValues);

    public async Task<List<T>> GetAllAsync()
        => await _set.ToListAsync();

    public async Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _set.Where(predicate).ToListAsync();

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        => await _set.FirstOrDefaultAsync(predicate);

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        => await _set.AnyAsync(predicate);

    public async Task AddAsync(T entity)
        => await _set.AddAsync(entity);

    public void Update(T entity)
        => _set.Update(entity);

    public void Remove(T entity)
        => _set.Remove(entity);

    public IQueryable<T> Query(bool asNoTracking = false)
        => asNoTracking ? _set.AsNoTracking() : _set.AsQueryable();
}