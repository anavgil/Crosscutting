namespace Crosscutting.Application.Dtos;

public interface IPagedResult<T> where T : class?
{
    int PageNumber { get; set; }

    int TotalPages { get; set; }

    bool IsFirstPage { get; set; }

    bool IsLastPage { get; set; }

    int Count { get; set; }

    IReadOnlyList<T?> Items { get; set; }
}

public class PagedResult<T> : IPagedResult<T> where T : class?
{
    public int PageNumber { get; set; }
    public int TotalPages { get; set; }
    public bool IsFirstPage { get; set; }
    public bool IsLastPage { get; set; }
    public int Count { get; set; }
    public IReadOnlyList<T?> Items { get; set; } = [];

    public static PagedResult<T> Create(
        IEnumerable<T?> items,
        int pageNumber,
        int pageSize,
        int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), pageNumber, "Page number must be 1 or greater.");
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "Page size must be 1 or greater.");
        }

        if (totalCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalCount), totalCount, "Total count must be zero or greater.");
        }

        var materialized = items.ToList();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<T>
        {
            Items = materialized,
            PageNumber = pageNumber,
            TotalPages = totalPages,
            IsFirstPage = pageNumber == 1,
            IsLastPage = pageNumber >= totalPages,
            Count = materialized.Count
        };
    }
}
