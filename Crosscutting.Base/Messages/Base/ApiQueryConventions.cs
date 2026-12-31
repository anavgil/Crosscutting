namespace Crosscutting.Application.Messages.Base;

public sealed record ApiSortField(string Field, bool Descending);

public sealed record ApiFilterField(string Field, string Value);

/// <summary>
/// Standard query parameter names and parsers for sort/filter whitelists.
/// </summary>
public static class ApiQueryConventions
{
    public const string IndexParameter = "index";
    public const string PageSizeParameter = "pageSize";
    public const string SortParameter = "sort";
    public const string FilterParameter = "filter";

    /// <summary>
    /// Parses a comma-separated sort expression such as <c>name,-price</c> against allowed fields.
    /// </summary>
    public static IReadOnlyList<ApiSortField> ParseSort(string? sort, IReadOnlyCollection<string> allowedFields)
    {
        ArgumentNullException.ThrowIfNull(allowedFields);

        if (string.IsNullOrWhiteSpace(sort))
        {
            return [];
        }

        var allowed = new HashSet<string>(
            allowedFields.Where(field => !string.IsNullOrWhiteSpace(field)),
            StringComparer.OrdinalIgnoreCase);

        var result = new List<ApiSortField>();

        foreach (var segment in sort.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var descending = segment.StartsWith('-');
            var field = descending ? segment[1..].Trim() : segment;

            if (field.Length == 0)
            {
                throw new ArgumentException("Sort field is required.", nameof(sort));
            }

            if (!allowed.Contains(field))
            {
                throw new ArgumentException($"Sort field '{field}' is not allowed.", nameof(sort));
            }

            result.Add(new ApiSortField(field, descending));
        }

        return result;
    }

    /// <summary>
    /// Parses a comma-separated filter expression such as <c>name:apple,category:fruit</c> against allowed fields.
    /// </summary>
    public static IReadOnlyList<ApiFilterField> ParseFilter(string? filter, IReadOnlyCollection<string> allowedFields)
    {
        ArgumentNullException.ThrowIfNull(allowedFields);

        if (string.IsNullOrWhiteSpace(filter))
        {
            return [];
        }

        var allowed = new HashSet<string>(
            allowedFields.Where(field => !string.IsNullOrWhiteSpace(field)),
            StringComparer.OrdinalIgnoreCase);

        var result = new List<ApiFilterField>();

        foreach (var segment in filter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = segment.IndexOf(':');

            if (separator <= 0)
            {
                throw new ArgumentException("Filter must use 'field:value' format.", nameof(filter));
            }

            var field = segment[..separator].Trim();
            var value = segment[(separator + 1)..].Trim();

            if (!allowed.Contains(field))
            {
                throw new ArgumentException($"Filter field '{field}' is not allowed.", nameof(filter));
            }

            if (value.Length == 0)
            {
                throw new ArgumentException($"Filter value for '{field}' is required.", nameof(filter));
            }

            result.Add(new ApiFilterField(field, value));
        }

        return result;
    }
}
