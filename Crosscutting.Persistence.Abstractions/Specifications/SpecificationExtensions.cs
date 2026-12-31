using System.Linq.Expressions;

namespace Crosscutting.Persistence.Abstractions.Specifications;

/// <summary>
/// Criteria composition helpers for specifications without changing <see cref="ISpecification{TEntity}"/>.
/// </summary>
public static class SpecificationExtensions
{
    public static ISpecification<TEntity> And<TEntity>(
        this ISpecification<TEntity> left,
        ISpecification<TEntity> right)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var criteria = CombineCriteria(left.Criteria, right.Criteria, Expression.AndAlso);
        return new ComposedSpecification<TEntity>(left, right, criteria);
    }

    public static ISpecification<TEntity> Or<TEntity>(
        this ISpecification<TEntity> left,
        ISpecification<TEntity> right)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var criteria = CombineCriteria(left.Criteria, right.Criteria, Expression.OrElse, emptyMeansTrue: true);
        return new ComposedSpecification<TEntity>(left, right, criteria);
    }

    public static ISpecification<TEntity> Not<TEntity>(this ISpecification<TEntity> specification)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(specification);

        if (specification.Criteria is null)
        {
            throw new InvalidOperationException("Cannot negate a specification without criteria.");
        }

        var negated = Expression.Lambda<Func<TEntity, bool>>(
            Expression.Not(specification.Criteria.Body),
            specification.Criteria.Parameters);

        return new ComposedSpecification<TEntity>(specification, null, negated);
    }

    private static Expression<Func<TEntity, bool>>? CombineCriteria<TEntity>(
        Expression<Func<TEntity, bool>>? left,
        Expression<Func<TEntity, bool>>? right,
        Func<Expression, Expression, BinaryExpression> merge,
        bool emptyMeansTrue = false)
        where TEntity : class
    {
        if (left is null && right is null)
        {
            return null;
        }

        if (left is null)
        {
            return emptyMeansTrue ? null : right;
        }

        if (right is null)
        {
            return emptyMeansTrue ? null : left;
        }

        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        var leftBody = new ParameterReplacer(left.Parameters[0], parameter).Visit(left.Body);
        var rightBody = new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body);

        return Expression.Lambda<Func<TEntity, bool>>(merge(leftBody, rightBody), parameter);
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == from ? to : base.VisitParameter(node);
    }

    private sealed class ComposedSpecification<TEntity> : ISpecification<TEntity>, ISpecificationOrdering<TEntity>
        where TEntity : class
    {
        private readonly List<Expression<Func<TEntity, object>>> thenBy = [];
        private readonly List<Expression<Func<TEntity, object>>> thenByDescending = [];

        public ComposedSpecification(
            ISpecification<TEntity> left,
            ISpecification<TEntity>? right,
            Expression<Func<TEntity, bool>>? criteria)
        {
            ArgumentNullException.ThrowIfNull(left);

            Criteria = criteria;
            Includes = right is null ? [.. left.Includes] : [.. left.Includes, .. right.Includes];
            IncludeStrings = right is null ? [.. left.IncludeStrings] : [.. left.IncludeStrings, .. right.IncludeStrings];
            OrderBy = left.OrderBy ?? right?.OrderBy;
            OrderByDescending = left.OrderByDescending ?? right?.OrderByDescending;
            GroupBy = left.GroupBy ?? right?.GroupBy;
            IsPagingEnabled = left.IsPagingEnabled || (right?.IsPagingEnabled ?? false);

            if (IsPagingEnabled)
            {
                var source = left.IsPagingEnabled ? left : right!;
                Skip = source.Skip;
                Take = source.Take;
            }

            AppendOrdering(left);
            if (right is not null)
            {
                AppendOrdering(right);
            }
        }

        public Expression<Func<TEntity, bool>>? Criteria { get; }
        public List<Expression<Func<TEntity, object>>> Includes { get; }
        public List<string> IncludeStrings { get; }
        public Expression<Func<TEntity, object>>? OrderBy { get; }
        public Expression<Func<TEntity, object>>? OrderByDescending { get; }
        public Expression<Func<TEntity, object>>? GroupBy { get; }
        public IReadOnlyList<Expression<Func<TEntity, object>>> ThenBy => thenBy;
        public IReadOnlyList<Expression<Func<TEntity, object>>> ThenByDescending => thenByDescending;
        public int Take { get; }
        public int Skip { get; }
        public bool IsPagingEnabled { get; }

        private void AppendOrdering(ISpecification<TEntity> specification)
        {
            if (specification is ISpecificationOrdering<TEntity> ordering)
            {
                thenBy.AddRange(ordering.ThenBy);
                thenByDescending.AddRange(ordering.ThenByDescending);
            }
        }
    }
}
