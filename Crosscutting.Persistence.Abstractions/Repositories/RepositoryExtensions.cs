using System.Linq.Expressions;

namespace Crosscutting.Persistence.Abstractions.Repositories;

/// <summary>
/// Convenience operations built on top of <see cref="IRepository{TEntity}"/> without expanding the interface.
/// </summary>
public static class RepositoryExtensions
{
    public static async Task<bool> ExistsAsync<TEntity>(
        this IRepository<TEntity> repository,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken ct = default)
        where TEntity : class, new()
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(predicate);

        var page = await repository.GetPaginatedAsync(
            predicate,
            index: 1,
            size: 1,
            disableTracking: true,
            ct: ct);

        return page.Data.Count > 0;
    }

    public static Task<bool> AnyAsync<TEntity>(
        this IRepository<TEntity> repository,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken ct = default)
        where TEntity : class, new()
        => repository.ExistsAsync(predicate, ct);

    public static async Task<int> CountAsync<TEntity>(
        this IRepository<TEntity> repository,
        Expression<Func<TEntity, bool>>? predicate = null,
        CancellationToken ct = default)
        where TEntity : class, new()
    {
        ArgumentNullException.ThrowIfNull(repository);

        var page = await repository.GetPaginatedAsync(
            predicate,
            index: 1,
            size: 1,
            disableTracking: true,
            ct: ct);

        return page.TotalPages;
    }

    public static Task<TEntity?> GetByIdAsync<TEntity, TKey>(
        this IRepository<TEntity> repository,
        TKey id,
        CancellationToken ct = default)
        where TEntity : class, IEntity<TKey>, new()
        where TKey : IComparable, IEquatable<TKey>
    {
        ArgumentNullException.ThrowIfNull(repository);

        return repository.GetSingleAsync(entity => entity.Id!.Equals(id), ct);
    }

    public static void AddRange<TEntity>(
        this IRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, new()
    {
        ArgumentNullException.ThrowIfNull(repository);
        repository.Add(entities);
    }

    public static void RemoveRange<TEntity>(
        this IRepository<TEntity> repository,
        IEnumerable<TEntity> entities)
        where TEntity : class, new()
    {
        ArgumentNullException.ThrowIfNull(repository);
        repository.Delete(entities);
    }
}
