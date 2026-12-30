# Contributing

Thanks for contributing to Crosscutting.

## Development setup

- .NET 10 SDK.
- Optional: Docker for the Redis Testcontainers integration test (the test is skipped locally when Docker is unavailable).

## Before opening a pull request

Run the same checks locally:

```bash
dotnet restore Crosscutting.slnx
dotnet format Crosscutting.slnx
dotnet build Crosscutting.slnx -c Release
dotnet test Crosscutting.slnx -c Release --no-build --no-restore
```

Requirements:

- `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` passes.
- Release build has 0 warnings and 0 errors (`TreatWarningsAsErrors` is enabled).
- Tests pass; the Redis container test runs on GitHub Ubuntu runners.

## Branches and pull requests

- Work on a feature or fix branch; do not push directly to `main`.
- Keep pull requests focused and update documentation when behavior changes.
- Every pull request triggers `.github/workflows/ci.yml`, which runs restore, Release build, format verification, tests with coverage, vulnerable-package audit, and package validation.
- Wait for CI to pass and for maintainer review before merging.

## Code and package conventions

- Package versions live only in `Directory.Packages.props` (Central Package Management). Never add `Version=` to a `PackageReference`.
- Shared build and package settings live in `Directory.Build.props` and `Directory.Build.targets`.
- Respect deliberate version pins: platform packages on the `10.0.x` line, MediatR `<= 12.5.0`, and the vulnerability overrides in `Crosscutting.Api`. Do not change them without explicit maintainer approval.
- Keep `ICommandBus`, `IQueryBus`, and `IEventBus` as the application-facing API; do not leak `IMediator` or `IPublisher` into application call sites.
- Update `CHANGELOG.md` under `[Unreleased]` for user-visible changes.

## Releases

- Maintainers publish releases from `v*` tags (for example `v2.0.1.0`; NuGet normalizes it to `2.0.1`).
- The seven package workflows pack and publish through NuGet Trusted Publishing (OIDC); no long-lived API keys are used.
- After a release is available on NuGet, update `PackageValidationBaselineVersion` in `Directory.Build.props`.
