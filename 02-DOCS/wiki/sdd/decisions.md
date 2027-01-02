# SDD Decisions

Append-only record of decisions taken during SDD/ASDD work.

## 2027-01-02 — Configurable authentication and authorization

- Authentication and authorization are disabled by default when their configuration section or flag is missing.
- In Production, starting with identity disabled fails unless an explicit opt-out is configured.
- When authentication is disabled, authorization requirements are satisfied and the current user is anonymous.
- Authorization cannot be enabled while authentication is disabled; startup fails.
- Implementation stays in `Crosscutting.Api` (plus the pure `ICurrentUser` contract in `Crosscutting.Common`); no new publishable package or release workflow.
- Configuration sections are `Crosscutting:Authentication` and `Crosscutting:Authorization`; Production opt-out is `Crosscutting:Authentication:AllowDisabledInProduction=false` by default.
- Authentication uses ASP.NET Core JwtBearer with OIDC authority metadata and configurable role/name claim types; offline tests inject a static signing key via JwtBearer post-configuration.
- RBAC policies use the `permission:<name>` convention with claim type `permission` by default; when authorization is disabled while authentication is enabled, permission policies require only an authenticated user.
- `ICurrentUser` lives in `Crosscutting.Common.Identity`; `Crosscutting.Api` registers an HTTP implementation when authentication is enabled and `AnonymousCurrentUser` otherwise. Persistence auditing keeps its `ICurrentUserProvider` abstraction unchanged; consumers can adapt it to `ICurrentUser`.
