namespace Crosscutting.Api.Identity;

/// <summary>
/// Holds the raw identity feature flags resolved from configuration at registration time.
/// Middleware decisions use these flags while option validation runs at host startup.
/// </summary>
internal sealed class IdentityFeatureState(bool authenticationEnabled, bool authorizationEnabled)
{
    public bool AuthenticationEnabled { get; } = authenticationEnabled;

    public bool AuthorizationEnabled { get; } = authorizationEnabled;
}
