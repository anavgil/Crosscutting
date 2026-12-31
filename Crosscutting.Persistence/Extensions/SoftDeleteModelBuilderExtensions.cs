using System.Linq.Expressions;
using Crosscutting.Persistence.Abstractions.Auditing;
using Microsoft.EntityFrameworkCore;

namespace Crosscutting.Persistence.Extensions;

public static class SoftDeleteModelBuilderExtensions
{
    /// <summary>
    /// Adds <c>!IsDeleted</c> global query filters to every entity implementing <see cref="ISoftDeletable"/>.
    /// Call this from <c>OnModelCreating</c>; use <c>IgnoreQueryFilters()</c> for administrative queries.
    /// </summary>
    public static ModelBuilder ApplySoftDeleteQueryFilters(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var isDeleted = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            var filter = Expression.Lambda(Expression.Not(isDeleted), parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }

        return modelBuilder;
    }
}
