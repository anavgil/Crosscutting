using Crosscutting.Persistence.Abstractions.Auditing;

namespace Crosscutting.Persistence.Interceptors;

public sealed class NullCurrentUserProvider : ICurrentUserProvider
{
    public string? UserId => null;
}
