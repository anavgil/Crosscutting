namespace Crosscutting.Application.Messages.Base;

/// <summary>
/// Limits used by API paging validation helpers.
/// </summary>
public sealed class ApiPagingOptions
{
    public int DefaultPageSize { get; set; } = 20;
    public int MaxPageSize { get; set; } = 100;
}
