# SDD Decisions

Append-only record of decisions taken during SDD/ASDD work.

## 2027-01-02 — Configurable authentication and authorization

- Authentication and authorization are disabled by default when their configuration section or flag is missing.
- In Production, starting with identity disabled fails unless an explicit opt-out is configured.
- When authentication is disabled, authorization requirements are satisfied and the current user is anonymous.
- Authorization cannot be enabled while authentication is disabled; startup fails.
