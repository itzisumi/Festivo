using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TicketService.Database.DbContext;

namespace TicketService.Database.Repositories;

public class ARepository<T> where T : class
{
    protected readonly Context _context;
    protected readonly DbSet<T> _dbSet;
    public bool AutoSaveChanges=false;

    public ARepository(Context context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.Where(predicate).ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        var ent=await _dbSet.AddAsync(entity);
        await SaveChangesAsync_p();
        return ent.Entity;
    }

    public virtual async Task AddRangeAsync(IEnumerable<T> entity)
    {
        await _dbSet.AddRangeAsync(entity);
        await SaveChangesAsync_p();
    }

    public virtual async Task<T> UpdateAsync(T entity)
    {
        var ent=_dbSet.Update(entity);
        await SaveChangesAsync_p();
        return ent.Entity;
    }

    public virtual async Task<T> RemoveAsync(T entity)
    {
        var ent=_dbSet.Remove(entity);
        await SaveChangesAsync_p();
        return ent.Entity;
    }

    private void SaveChanges_p()
    {
        if(AutoSaveChanges)
            _context.SaveChanges();
    }

    private async Task SaveChangesAsync_p()
    {
        if(AutoSaveChanges)
            await _context.SaveChangesAsync();
    }
    
    public void SaveChanges()
    {
        _context.SaveChanges();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}