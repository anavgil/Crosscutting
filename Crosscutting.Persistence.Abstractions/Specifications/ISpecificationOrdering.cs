using System.Linq.Expressions;

namespace Crosscutting.Persistence.Abstractions.Specifications;

/// <summary>
/// Optional secondary ordering clauses for a specification.
/// </summary>
public interface ISpecificationOrdering<TEntity> where TEntity : class
{
    IReadOnlyList<Expression<Func<TEntity, object>>> ThenBy { get; }

    IReadOnlyList<Expression<Func<TEntity, object>>> ThenByDescending { get; }
}
