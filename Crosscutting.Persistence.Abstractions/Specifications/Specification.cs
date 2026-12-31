using System.Linq.Expressions;

namespace Crosscutting.Persistence.Abstractions.Specifications;

public abstract class Specification<TEntity> : ISpecification<TEntity>, ISpecificationOrdering<TEntity> where TEntity : class
{
    private readonly List<Expression<Func<TEntity, object>>> thenBy = [];
    private readonly List<Expression<Func<TEntity, object>>> thenByDescending = [];

    public Expression<Func<TEntity, bool>>? Criteria { get; }
    public List<Expression<Func<TEntity, object>>> Includes { get; } = [];
    public List<string> IncludeStrings { get; } = [];
    public Expression<Func<TEntity, object>>? OrderBy { get; private set; }
    public Expression<Func<TEntity, object>>? OrderByDescending { get; private set; }
    public Expression<Func<TEntity, object>>? GroupBy { get; private set; }

    public IReadOnlyList<Expression<Func<TEntity, object>>> ThenBy => thenBy;
    public IReadOnlyList<Expression<Func<TEntity, object>>> ThenByDescending => thenByDescending;

    public int Take { get; private set; }
    public int Skip { get; private set; }
    public bool IsPagingEnabled { get; private set; } = false;

    protected Specification()
    {
    }

    protected Specification(Expression<Func<TEntity, bool>> criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        Criteria = criteria;
    }

    protected virtual void AddInclude(Expression<Func<TEntity, object>> includeExpression)
    {
        ArgumentNullException.ThrowIfNull(includeExpression);
        Includes.Add(includeExpression);
    }

    protected virtual void AddInclude(string includeString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(includeString);
        IncludeStrings.Add(includeString);
    }

    protected virtual void AddOrderBy(Expression<Func<TEntity, object>> orderByExpression)
    {
        ArgumentNullException.ThrowIfNull(orderByExpression);
        OrderBy = orderByExpression;
    }

    protected virtual void AddOrderByDescending(Expression<Func<TEntity, object>> orderByDescExpression)
    {
        ArgumentNullException.ThrowIfNull(orderByDescExpression);
        OrderByDescending = orderByDescExpression;
    }

    protected virtual void AddThenBy(Expression<Func<TEntity, object>> thenByExpression)
    {
        ArgumentNullException.ThrowIfNull(thenByExpression);
        thenBy.Add(thenByExpression);
    }

    protected virtual void AddThenByDescending(Expression<Func<TEntity, object>> thenByDescExpression)
    {
        ArgumentNullException.ThrowIfNull(thenByDescExpression);
        thenByDescending.Add(thenByDescExpression);
    }

    protected virtual void ApplyGroupBy(Expression<Func<TEntity, object>> groupByExpression)
    {
        ArgumentNullException.ThrowIfNull(groupByExpression);
        GroupBy = groupByExpression;
    }

    protected virtual void ApplyPaging(int skip, int take)
    {
        if (skip < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skip), skip, "Skip must be zero or greater.");
        }

        if (take < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(take), take, "Take must be one or greater.");
        }

        Skip = skip;
        Take = take;
        IsPagingEnabled = true;
    }
}
