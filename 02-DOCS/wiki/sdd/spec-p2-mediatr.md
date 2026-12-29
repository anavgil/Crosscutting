---
type: spec
status: completed
feature: P2 MediatR Validation
version: 1.0.0
---

# Spec: P2 MediatR Validation

## Problem

The application-facing buses (`ICommandBus`, `IQueryBus`, `IEventBus`) delegate to MediatR but concrete messages can fail only at dispatch time if they do not implement `IRequest<TResult>` or `INotification`.

This creates runtime mismatches, weak startup guarantees and a partial implementation boundary.

## Goals

- Validate concrete commands, queries and events at startup or registration.
- Preserve MediatR as an internal implementation engine.
- Keep application-facing bus APIs stable.
- Improve diagnostics for mismatched message contracts.
- Add smoke coverage for command/query/event dispatch.

## Non-goals

- Remove MediatR.
- Replace MediatR handlers or behaviors.
- Change pipeline behavior semantics.
- Change event publication ordering or transactions.

## Scenarios

### Command registration

- A concrete command implementing `ICommand<TResult>` must implement `IRequest<TResult>`.
- If not, startup should fail with a clear exception naming the command and expected MediatR contract.

### Query registration

- A concrete query implementing `IQuery<TResult>` must implement `IRequest<TResult>`.
- If not, startup should fail with a clear exception.

### Event registration

- A concrete event implementing `IEvent` must implement `INotification`.
- If not, startup should fail with a clear exception.

### Dispatch

- Valid command/query/event messages reach MediatR handlers and pipelines.
- Cancellation tokens propagate.
- Event collection remains sequential.

## Acceptance criteria

- Startup or DI registration detects mismatched concrete message types discovered in the configured assembly.
- Runtime adapters no longer rely on silent/incomplete type mismatches.
- A mismatched type produces an actionable exception with type name and required contract.
- Valid command/query/event smoke passes.
- `dotnet build Crosscutting.sln -c Release` remains 0 warnings/0 errors.
- Public bus contracts remain source-compatible.

## Decisions (approved)

1. Validation timing: startup fail-fast via `IHostedService` or `IStartable` service registered by `AddApplicationCrosscutting`.
2. Assembly scope: validate only classes in the assembly passed to `AddApplicationCrosscutting`.
3. Missing handlers: fail startup if a command/query/event has its own abstraction but no MediatR handler/notification handler.

## Clarified acceptance

- A concrete command implementing `ICommand<TResult>` must implement `IRequest<TResult>` and have exactly one resolvable `IRequestHandler<..., TResult>`.
- A concrete query implementing `IQuery<TResult>` must implement `IRequest<TResult>` and have exactly one resolvable `IRequestHandler<..., TResult>`.
- A concrete event implementing `IEvent` must implement `INotification` and have at least one `INotificationHandler<...>`.
- Multiple handlers for commands/queries are treated as configuration errors.
- Events can have zero or more notification handlers? The decision says missing handlers fail; therefore at least one handler is required.
