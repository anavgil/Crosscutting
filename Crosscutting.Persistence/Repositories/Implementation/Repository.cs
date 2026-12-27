#nullable enable

using Crosscutting.Persistence.Abstractions.Repositories;
using Crosscutting.Persistence.Abstractions.Specifications;
using Crosscutting.Persistence.Extensions;
using Crosscutting.Persistence.Specifications;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Crosscutting.Persistence.Repositories.Implementation;

public class Repository<TEntity, TContext> : IRepository<TEntity>
    where TEntity : class, new()
    where TContext : DbContext
{
    public const int PAGINATION_SIZE = 20;
    protected readonly DbSet<TEntity> DbSet;
    protected readonly TContext _context;

    public Repository(TContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        DbSet = context.Set<TEntity>();
        _context = context;
    }

    public void Add(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        DbSet.Add(entity);
    }

    public void Add(IEnumerable<TEntity> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        DbSet.AddRange(entities);
    }

    public void Delete(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        DbSet.Remove(entity);
    }

    public void Delete(IEnumerable<TEntity> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        DbSet.RemoveRange(entities);
    }

    public async Task<IReadOnlyList<TEntity>> GetAsync(Expression<Func<TEntity, bool>>? filter = null,
                                                        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
                                                        List<Expression<Func<TEntity, object>>>? includes = null,
                                                        bool disableTracking = true, CancellationToken ct = default)
    {
        IQueryable<TEntity> query = DbSet;

        if (disableTracking) query = query.AsNoTracking();

        if (includes != null)
        {
            query = includes.Aggregate(query, (current, include) => current.Include(include));
            query = query.AsSplitQuery();
        }

        if (filter != null) query = query.Where(filter);

        if (orderBy != null)
            return await orderBy(query).ToListAsync(ct);

        return await query.ToListAsync(ct);
    }

    public async Task<IPaginate<TEntity>> GetPaginatedAsync(Expression<Func<TEntity, bool>>? filter = null,
                                Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
                                List<Expression<Func<TEntity, object>>>? includes = null,
                                int index = 1, int size = PAGINATION_SIZE,
                                bool disableTracking = true,
                                CancellationToken ct = default)
    {
        if (index < 1)
            throw new ArgumentOutOfRangeException(nameof(index), index, "Page index must be 1 or greater.");

        if (size < 1)
            throw new ArgumentOutOfRangeException(nameof(size), size, "Page size must be 1 or greater.");

        IQueryable<TEntity> query = DbSet;

        if (disableTracking) query = query.AsNoTracking();

        if (includes != null) query = includes.Aggregate(query, (current, include) => current.Include(include));

        if (filter != null) query = query.Where(filter);

        if (orderBy != null)
            return await orderBy(query).ToPagedListAsync(index, size, ct);

        return await query.ToPagedListAsync(index, size, ct);
    }

    public TEntity? GetSingle(Expression<Func<TEntity, bool>> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return DbSet.SingleOrDefault(condition);
    }

    public async Task<TEntity?> GetSingleAsync(Expression<Func<TEntity, bool>> condition, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return await DbSet.SingleOrDefaultAsync(condition, ct);
    }

    public void Update(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        DbSet.Update(entity);
    }

    public void Update(IEnumerable<TEntity> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        DbSet.UpdateRange(entities);
    }

    [Obsolete("Use the FormattableString overload to prevent SQL injection and pass parameters safely.")]
    public async Task<IEnumerable<TObject>> GetSQLQueryResult<TObject>(string query, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var querySQL = await _context.Database.SqlQuery<TObject>($"{query}").ToListAsync(ct);

        return querySQL;
    }

    public async Task<IEnumerable<TObject>> GetSQLQueryResult<TObject>(FormattableString query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var querySQL = await _context.Database.SqlQuery<TObject>(query).ToListAsync(ct);

        return querySQL;
    }

    public IEnumerable<TEntity> FindWithSpecificationPattern(ISpecification<TEntity> specification)
    {
        return SpecificationBuilder<TEntity>.GetQuery(DbSet.AsQueryable(), specification);
    }

}
