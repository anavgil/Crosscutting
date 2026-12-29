---
type: plan
status: completed
feature: P2 MediatR Validation
spec: spec-p2-mediatr.md
version: 0.1.0
---

# Plan: P2 MediatR Validation

## 1. Startup validator

### Files

- `Crosscutting.Base/Messaging/MediatR/MediatRMessageContractValidator.cs`
- `Crosscutting.Base/DependencyInjection/ServiceCollectionExtensions.cs`

### Implementation

- Add `IHostedService`/startup validator registered in `AddApplicationCrosscutting`.
- It receives the configured assembly and `IServiceProvider`.
- It scans non-abstract, non-generic types in that assembly.
- For types implementing `ICommand<TResult>`:
  - find the `TResult` generic argument;
  - verify `IRequest<TResult>` is implemented;
  - verify exactly one `IRequestHandler<Command, TResult>` service can resolve;
- For types implementing `IQuery<TResult>`:
  - same checks.
- For types implementing `IEvent`:
  - verify `INotification` is implemented;
  - verify at least one `INotificationHandler<Event>` service can resolve.

### Diagnostics

- Throw `InvalidOperationException` with type name and required/actual contracts.
- Include assembly name and class name in every failure.

## 2. Dispatch hardening

- Keep adapter runtime checks as a defense in depth.
- Use clear invalid-state exceptions if a bus receives mismatched types.
- No casts to `object` remain if a typed MediatR Send overload can be used.

## 3. Verification

- Valid command/query/event smoke passes.
- Invalid command smoke throws startup exception before host Start completes.
- Invalid query smoke throws startup exception.
- Missing notification handler smoke throws startup exception.
- Build Release 0/0.
- Application package pack smoke.

## 4. Documentation

- Update README and AGENTS to state startup validation and handler requirements.
