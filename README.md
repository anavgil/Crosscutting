# Crosscutting

Shared crosscutting concerns for the `ang-*` services, as a set of **.NET 10** class libraries (`net10.0`, migrated from .NET 8 in December 2026):

- **API pipeline** — Serilog request logging, exception handling + ProblemDetails, configurable security headers, explicit CORS origins, configuration-driven JWT/OIDC authentication and claim-based RBAC (`permission:<name>` policies, `ICurrentUser`), antiforgery, rate limiting, health checks (`/health`), API versioning (Asp.Versioning), idempotent mutating requests (`Idempotency-Key`) and OpenTelemetry traces/metrics exported to an OTLP collector.
- **Application pipeline** — MediatR with validation, logging and transactional pipeline behaviors, optional query caching (`ang-Crosscutting.Application.Caching`), FluentValidation and Mapster wired through DI.
- **Persistence** — generic repository, unit of work and specification pattern on top of Entity Framework Core.
- **Cache** — `ICacheService` over StackExchange.Redis, with an in-memory fallback.
- **Configuration** — binders for `GlobalSettings`, Serilog, exceptions and Redis, plus `CustomValidationException`.

There is no runnable app in this repository: the libraries are consumed through the DI / application-builder extensions below.

[![NuGet](https://img.shields.io/nuget/v/ang-Crosscutting.Common.svg)](https://www.nuget.org/packages/ang-Crosscutting.Common/)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-purple.svg)](https://dotnet.microsoft.com/)

## NuGet packages

Published from this repository (package id = `ang-<assembly>`):

| Package | Project | Contents |
|---|---|---|
| `ang-Crosscutting.Common` | `Croscutting.Common/` | Configuration binders, `GlobalSettings`, exceptions, `ICurrentUser` and idempotency contracts |
| `ang-Crosscutting.Domain` | `Crosscutting.Domain/` | Identity-based entity base and domain primitives (no EF Core dependency) |
| `ang-Crosscutting.Application` | `Crosscutting.Base/` | MediatR behaviors, FluentValidation, Mapster, API messages/DTOs |
| `ang-Crosscutting.Application.Caching` | `Crosscutting.Application.Caching/` | Optional query caching and cache invalidation pipeline behaviors |
| `ang-Crosscutting.Api` | `Crosscutting.Api/` | Service/host registration, configurable authentication/authorization, middlewares, endpoints, observability |
| `ang-Crosscutting.Persistence` | `Crosscutting.Persistence/` | Repository, unit of work, specifications, pagination |
| `ang-Crosscutting.Persistence.Abstractions` | `Crosscutting.Persistence.Abstractions/` | Interfaces for the above |
| `ang-Crosscutting.Cache` | `Crosscutting.Cache/` | Hybrid Cache (`GetOrCreateAsync`, Set/Get/Remove, Redis or in-memory L2) and cache-backed idempotency store |

`Crosscutting.Tests` is part of the solution but is **not** published to NuGet.

## Requirements

- .NET 10 SDK to build; consumers target `net10.0`.
- Optional at runtime: Redis (if `RedisSettingsBinder.UseRedis = true`), an OpenTelemetry collector on gRPC `:4317` (if `UseOpenTelemetry`) and a JWT/OIDC issuer (if `Crosscutting:Authentication:Enabled = true`).
- Referencing `ang-Crosscutting.Api` pulls in the ASP.NET Core shared framework via an explicit `FrameworkReference`.

## Usage

### 1. Logging (host)

```csharp
Host.CreateDefaultBuilder()
    .UseCrosscuttingLogging()   // Serilog configured from the "Serilog" section + trace/span enrichment
    .ConfigureServices((ctx, services) => { ... });
```

`UseCrosscuttingLoggingWithOPT(configuration)` additionally exports every log to the OTLP collector (`{CollectorUrl}/v1/logs`) with `TraceId`/`SpanId` fields and `service.name` resource attribute.

### 2. Services — `AddCrosscuttingApi`

```csharp
builder.Services.AddCrosscuttingApi(builder.Configuration, settings =>
{
    settings.SetRateLimit().SetHealthChecks().SetOpenTelemetry().SetApiVersioning().SetIdempotency();
});
```

| `GlobalSettings` flag | What it adds |
|---|---|
| `SetRateLimit()` | Fixed-window rate limiter (4 requests / 12 s, queue of 2) and `429` responses with `Retry-After` |
| `SetHealthChecks()` | `/health` JSON response via the HealthChecks UI writer; registers the `api_status` check. EF-backed `/health-ui` storage is not included to avoid pulling EF Core into `Crosscutting.Api`. |
| `SetOpenTelemetry()` | Traces + metrics exported over OTLP/gRPC (`ObservabilityOptions.CollectorUrl`, default `http://localhost:4317`), with ASP.NET Core and HttpClient instrumentation |
| `SetApiVersioning()` | Asp.Versioning with URL-segment and `X-Api-Version` header readers, versions reported through the API explorer |
| `SetIdempotency()` | Enables `IdempotencyMiddleware` in `UseCrosscuttingApi` for mutating requests carrying an `Idempotency-Key` header |

Always registered regardless of flags: antiforgery, `CustomExceptionHandler` + ProblemDetails, routing and CORS. `AddCrosscuttingApi` does **not** register Serilog or replace the host `ILoggerFactory`; configure Serilog in the host with `UseCrosscuttingLogging()`/`UseSerilog(...)`. `UseCrosscuttingApiEarly()` adds Serilog request logging only when Serilog services (`DiagnosticContext`) are present.

The exception pipeline maps domain-neutral exceptions to stable HTTP problem details:

- `BadHttpRequestException` and `ArgumentException` → 400.
- `CustomValidationException` → 400 with structured `errors` containing `Property`, `Error` and `Severity`.
- `UnauthorizedException` → 401.
- `ForbiddenException` → 403.
- `NotFoundException` → 404.
- `ConflictException` and `InvalidOperationException` → 409.
- `ServiceUnavailableException` → 503.
- Unknown exceptions → 500.

Every mapped problem includes `correlationId` and `traceId` where available. `ExceptionProblemDetailsMapper` is public for consistent custom handlers; it should not expose inner exception messages or stack traces. CORS uses explicit origins from `CorsOptions`; wildcard origins require explicit opt-in.

> ⚠️ `SetOpenTelemetry()` registers `ObservabilityOptions` with fail-fast validation. Missing `ServiceName` or an invalid/non-absolute HTTP(S) `CollectorUrl` prevents startup:
>
> ```json
> { "ObservabilityOptions": { "ServiceName": "my-service", "CollectorUrl": "http://localhost:4317" } }
> ```

### 3. Application pipeline — `AddApplicationCrosscutting`

```csharp
builder.Services.AddApplicationCrosscutting(typeof(SomeCommand).Assembly);
```

Registers MediatR internally from the given assembly plus three open pipeline behaviors — `ValidationPipelineBehavior` (runs every `IValidator<TRequest>` and throws `CustomValidationException` on failure), `RequestResponseLoggingBehavior` and `TransactionalPipelineBehavior` (opt-in via `ITransactionalRequest`) — then FluentValidation validators and Mapster mappings from the same assembly.

It also registers application-facing buses: `ICommandBus`, `IQueryBus`, and `IEventBus`. Your application code should depend on these interfaces; MediatR implementations remain encapsulated in `Crosscutting.Application.Messaging.MediatR`.

Concrete commands, queries and events must implement their crosscutting abstraction and, while MediatR remains the internal engine, also implement the corresponding MediatR contract:

#### Optional FluentResults support

FluentResults remains opt-in and backward-compatible. Handlers may return `FluentResults.Result` or `FluentResults.Result<T>` while application-facing `ICommandBus`/`IQueryBus` contracts keep their existing generic result shape. The validation pipeline recognizes `Result`/`Result<T>` responses and returns a `ValidationResultError` instead of throwing `CustomValidationException`; handlers that return ordinary values keep the existing exception behavior.

Typed errors live in `Crosscutting.Common.Results`:

```csharp
using Crosscutting.Common.Results;
using FluentResults;

public sealed record GetProductQuery(Guid Id)
    : IQuery<Result<ProductDto>>, IRequest<Result<ProductDto>>;

public sealed class GetProductHandler : IRequestHandler<GetProductQuery, Result<ProductDto>>
{
    public Task<Result<ProductDto>> Handle(GetProductQuery request, CancellationToken ct)
        => Task.FromResult(Result.Fail<ProductDto>(
            ResultErrorFactory.NotFound("Product was not found.")));
}
```

`Crosscutting.Api.Middlewares.FluentResultsProblemDetailsMapper` converts successful and failed results to HTTP status and `ProblemDetails`; typed status mapping covers validation `400`, unauthorized `401`, forbidden `403`, not found `404`, conflict `409` and unavailable `503`. This mapping is opt-in and does not replace `ExceptionProblemDetailsMapper`.

```csharp
// Command
public sealed record CreateOrderCommand(Guid CustomerId)
    : ICommand<Guid>, IRequest<Guid>;

public sealed class CreateOrderHandler
    : IRequestHandler<CreateOrderCommand, Guid>
{
    public Task<Guid> Handle(CreateOrderCommand request, CancellationToken ct)
        => Task.FromResult(Guid.NewGuid());
}

// Query
public sealed record GetOrderQuery(Guid Id)
    : IQuery<OrderDto>, IRequest<OrderDto>;

public sealed class GetOrderQueryHandler
    : IRequestHandler<GetOrderQuery, OrderDto>
{
    public Task<OrderDto> Handle(GetOrderQuery request, CancellationToken ct)
        => LoadOrderAsync(request.Id, ct);
}

// Event
public sealed record OrderCreatedEvent(Guid Id)
    : IEvent, INotification;

public sealed class OrderCreatedHandler
    : INotificationHandler<OrderCreatedEvent>
{
    public Task Handle(OrderCreatedEvent notification, CancellationToken ct)
        => Task.CompletedTask;
}

// Application/service code
Guid id = await commandBus.SendAsync(new CreateOrderCommand(customerId), ct);
OrderDto order = await queryBus.SendAsync(new GetOrderQuery(id), ct);
await eventBus.PublishAsync(new OrderCreatedEvent(id), ct);
```

### Messaging rules

- Application/business code must inject `ICommandBus`, `IQueryBus`, or `IEventBus`; direct `IMediator`/`IPublisher` usage is an infrastructure leak.
- The assembly passed to `AddApplicationCrosscutting(...)` is validated at hosted-service startup: commands/queries require their MediatR request contract and exactly one handler; events require `INotification` and at least one notification handler.
- The cancellation token is propagated through the bus and MediatR pipeline.
- Validation failures throw `CustomValidationException` through `ValidationPipelineBehavior`; other handler exceptions are not translated automatically.
- MediatR is currently an internal implementation detail. Replacing it does not require changing command/query/event call sites, but concrete adapters and handlers must be migrated together.
- `IEventBus.PublishAsync(IEnumerable<IEvent>, ...)` publishes events sequentially; it does not imply an atomic transaction.

#### Transactions in the pipeline

Commands opt into an explicit transaction by implementing `ITransactionalRequest` alongside `ICommand<TResult>` and `IRequest<TResult>`:

```csharp
using Crosscutting.Application.Messaging;

public sealed record PlaceOrderCommand(Guid OrderId)
    : ICommand<Guid>, IRequest<Guid>, ITransactionalRequest;

public sealed class PlaceOrderCommandHandler
    : IRequestHandler<PlaceOrderCommand, Guid>
{
    public Task<Guid> Handle(PlaceOrderCommand request, CancellationToken ct)
        => Task.FromResult(request.OrderId);
}
```

With `ConfigurePersistenceLayer<TContext>()` (or any `ITransactionalUnitOfWork` registration), `TransactionalPipelineBehavior` runs after validation and logging, opens a transaction, invokes the handler with the same cancellation token, calls `IUnitOfWork.CompleteAsync`, commits the transaction, and rolls back the transaction plus `IUnitOfWork.RollbackAsync` on exceptions or cancellation. Non-transactional requests pass through unchanged; if a transactional request is sent without an `ITransactionalUnitOfWork`, it fails with a clear `InvalidOperationException`.

- Ordering: `ValidationPipelineBehavior` → `RequestResponseLoggingBehavior` → [`QueryCachingPipelineBehavior` → `CacheInvalidationPipelineBehavior` when `AddApplicationCaching()` is registered] → `TransactionalPipelineBehavior` → handler. Invalid requests never open a transaction, and cache hits skip the transaction.
- Nested transactional requests join the active transaction: only the outermost transaction commits; inner commits are no-ops. There is no savepoint isolation, so let inner failures propagate when the whole operation must roll back.
- Cleanup rollback uses `CancellationToken.None` so a canceled request still attempts rollback; the original exception or cancellation is rethrown.
- The persistence bridge is `ang-Crosscutting.Persistence.Abstractions` (`ITransactionalUnitOfWork` and `IUnitOfWorkTransaction`); the EF Core implementation lives in `Crosscutting.Persistence` and no EF types appear in application-facing contracts.
- Domain events raised during a handler still need outbox semantics to guarantee reliable dispatch after commit; publishing them before commit can lose events or emit events for rolled-back changes.

#### Query caching

Query caching lives in the optional bridge package `ang-Crosscutting.Application.Caching`, so `ang-Crosscutting.Application` has no dependency on Cache. Register `AddCache` (for `ICacheService`) and call `AddApplicationCaching()` **after** `AddApplicationCrosscutting(...)`; the behaviors are inserted between logging and transactional behavior (`Validation → Logging → QueryCaching → CacheInvalidation → Transactional → handler`), and calling `AddApplicationCaching()` first fails with a clear `InvalidOperationException`:

```csharp
using Crosscutting.Application.Caching;
using Crosscutting.Application.Caching.DependencyInjection;
using Crosscutting.Cache.Keys;
using Microsoft.Extensions.Caching.Hybrid;

services.AddApplicationCrosscutting(typeof(Program).Assembly);
services.AddCache(configuration);
services.AddApplicationCaching();

public sealed record GetProductQuery(Guid ProductId, string? TenantId)
    : IQuery<string>, IRequest<string>, ICacheableQuery
{
    public string CacheKey => CacheKeys.Create("products", TenantId, "by-id", ProductId.ToString());
    public IReadOnlyCollection<string> CacheTags => [CacheKeys.CreateTag("products", TenantId)];
    public HybridCacheEntryOptions? EntryOptions => new()
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(1)
    };
}
```

`ICacheableQuery` exposes `CacheKey` (required, non-empty), `CacheTags` (default empty) and `EntryOptions` (default `null`). The behavior calls `ICacheService.GetOrCreateAsync` with those values and the request cancellation token. Handler exceptions propagate and are not cached; non-cacheable queries pass through unchanged. Empty keys or tags fail with `InvalidOperationException` before touching the cache.

Write commands can invalidate cached queries by implementing `ICacheInvalidatingRequest`:

```csharp
using Crosscutting.Application.Caching;

public sealed record UpdateProductCommand(Guid ProductId, string? TenantId)
    : ICommand<bool>, IRequest<bool>, ICacheInvalidatingRequest
{
    public IReadOnlyCollection<string> CacheTags => [CacheKeys.CreateTag("products", TenantId)];
}
```

After the handler succeeds (and, for `ITransactionalRequest` commands, after the transaction commits), `CacheInvalidationPipelineBehavior` calls `ICacheService.RemoveByTagAsync` for each tag (respecting cancellation); a failed handler or a failed commit leaves the cache untouched. Cache hits on `ICacheableQuery` requests that also implement `ITransactionalRequest` return before `TransactionalPipelineBehavior`, so they do not open an empty transaction. Use tenant-scoped tags from `CacheKeys.CreateTag` so invalidation stays isolated per tenant.

#### API paging, filtering and response conventions

`Crosscutting.Application` provides small helpers built on `PagedResult`, `ApiPagedRequest` and `ApiResponseBase`:

- `ApiPagingOptions` defaults to 20 items per page with a maximum of 100. `ApiPagingOptionsValidator` rejects invalid option values, and `ApiPagedRequestValidator` rejects `Index < 1` and `PageSize` outside `1..MaxPageSize`.
- `PagedResult<T>.Create(items, pageNumber, pageSize, totalCount)` builds page metadata (`TotalPages`, `IsFirstPage`, `IsLastPage`, `Count`) and rejects invalid arguments.
- `ApiResponses` creates consistent envelopes: `Success`, `Failure`, `SuccessScalar`, `FailureScalar`, `Paged`, `FromPaged` and `FailurePaged`.
- `ApiQueryConventions` defines standard query names (`index`, `pageSize`, `sort`, `filter`) and whitelist-based parsers for `sort=name,-price` and `filter=category:fruit`. Unknown or malformed fields throw `ArgumentException`, which the API exception mapper turns into a 400 response.

Complete minimal API endpoint example:

```csharp
app.MapGet("/products", async (
    int? index,
    int? pageSize,
    string? sort,
    string? filter,
    IQueryBus queryBus,
    IOptions<ApiPagingOptions> pagingOptions,
    CancellationToken ct) =>
{
    var options = pagingOptions.Value;
    var paging = new ApiPagedRequest(
        index ?? 1,
        pageSize ?? options.DefaultPageSize);

    var validation = await new ApiPagedRequestValidator(options).ValidateAsync(paging, ct);
    if (!validation.IsValid)
    {
        return Results.BadRequest(ApiResponses.FailurePaged<ProductDto>(
            validation.Errors
                .Select(error => new ApiError(error.PropertyName, error.ErrorMessage))
                .ToArray()));
    }

    var sortFields = ApiQueryConventions.ParseSort(sort, ["name", "price"]);
    var filters = ApiQueryConventions.ParseFilter(filter, ["category"]);
    var paged = await queryBus.SendAsync(
        new SearchProductsQuery(paging.Index, paging.PageSize, sortFields, filters),
        ct);

    return Results.Ok(ApiResponses.FromPaged(paged));
});
```

`SearchProductsQuery`, `ProductDto` and the handler are application-owned types; `SearchProductsQuery` implements `IQuery<PagedResult<ProductDto>>` and the handler composes paging, whitelisted `sort`/`filter` fields and `IPagedResult<ProductDto>`. The endpoint only maps the request, validates paging and returns the standard envelope.

### 4. Persistence — `ConfigurePersistenceLayer`

```csharp
builder.Services.AddDbContext<MyDbContext>(...);
builder.Services.ConfigurePersistenceLayer<MyDbContext>();   // two-context overload also available
```

Resolves a scoped `IUnitOfWork` → `GetRepository<TEntity>()` → `IRepository<TEntity>` with `GetAsync`, `GetPaginatedAsync`, `GetSingle(Async)`, `Add`/`Update`/`Delete` and `FindWithSpecificationPattern(ISpecification<TEntity>)`, plus `QueryableExtensions.ToPagedListAsync(page, pageSize)`.

`ConfigurePersistenceLayer<TContext>()` registers `IUnitOfWork<TContext>` and `ITransactionalUnitOfWork<TContext>` for that context, and the non-generic `IUnitOfWork`/`ITransactionalUnitOfWork` aliases point to it. Multi-context overloads (`ConfigurePersistenceLayer<TContext, TContext1>`, `...<TContext, TContext1, TContext2>`) register each context's typed unit of work once and keep the non-generic aliases pointing deterministically to the first configured context; resolve `IUnitOfWork<TContext1>`/`ITransactionalUnitOfWork<TContext1>` when working with another context. `TransactionalPipelineBehavior` uses the non-generic `ITransactionalUnitOfWork`, so transactional requests are bound to the default (first) context.

> The page number is **1-based**: `ToPagedListAsync` computes `Skip((page - 1) * pageSize)`, so passing `0` would throw.

Entity configuration base class (in `Crosscutting.Persistence`, namespace `Crosscutting.Persistence.Configurations`):

```csharp
using Crosscutting.Persistence.Configurations;

public class ProductConfiguration : ConfigurationEntityBase<Product>
{
    protected override string[] KeyPropertyNames => [nameof(Product.Id)];
    public override void AppendConfig(EntityTypeBuilder<Product> builder) { ... }
}
```

For raw SQL, use `GetSQLQueryResult<T>(FormattableString)` so values are parameterized. Plain string SQL overloads are not available.

`IUnitOfWork.Rollback()` reloads Modified/Deleted tracked entities and detaches Added entities. `RollbackAsync(...)` is the preferred async form. UnitOfWork disposal clears repository cache but does not dispose the injected `DbContext`; DI owns the DbContext lifetime.

#### Repository helpers and specifications

Repository convenience operations are extension methods so `IRepository<TEntity>` remains compatible for 3.x:

```csharp
var exists = await repository.ExistsAsync(product => product.Sku == sku, ct);
var any = await repository.AnyAsync(product => product.Price > 100, ct);
var count = await repository.CountAsync(product => product.IsActive, ct);
var product = await repository.GetByIdAsync(productId, ct); // entity implements IEntity<TKey>

repository.AddRange(newProducts);
repository.RemoveRange(obsoleteProducts);
```

`CountAsync` uses the standard pagination contract (`GetPaginatedAsync` with page size 1 and `IPaginate.TotalPages`), so custom repository implementations must keep standard paging semantics. `GetByIdAsync` requires the entity to implement `IEntity<TKey>`.

Specifications keep the existing `ISpecification<TEntity>` interface and support fluent criteria composition:

```csharp
var activeRecent = new ActiveProductsSpec().And(new CreatedSinceSpec(since));
var activeOrFeatured = new ActiveProductsSpec().Or(new FeaturedProductsSpec());
var inactive = new ActiveProductsSpec().Not();
```

`And`/`Or` merge includes and preserve ordering/paging metadata; `Not` requires criteria and throws otherwise. Derive from `Specification<TEntity>` and use `AddThenBy`/`AddThenByDescending` for secondary ordering; `SpecificationBuilder<TEntity>` applies them through the optional `ISpecificationOrdering<TEntity>` contract. `ApplyPaging` requires `skip >= 0` and `take >= 1`, and the builder rejects invalid paging contracts from custom `ISpecification<TEntity>` implementations. Blank string includes are ignored.

#### Auditing and soft delete

Entities can opt into audit and soft-delete fields through `IAuditableEntity` and `ISoftDeletable` from `Crosscutting.Persistence.Abstractions.Auditing`:

```csharp
using Crosscutting.Persistence.Abstractions.Auditing;

public sealed class Product : IAuditableEntity, ISoftDeletable
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
}
```

`ConfigurePersistenceLayer` registers two scoped `SaveChangesInterceptor`s:

- `AuditableEntityInterceptor` stamps `CreatedAt`/`CreatedBy` on insert and `UpdatedAt`/`UpdatedBy` on update; created fields are protected from later modifications.
- `SoftDeleteInterceptor` converts deletes into updates setting `IsDeleted`, `DeletedAt` and `DeletedBy`; if the entity also implements `IAuditableEntity`, the update audit fields are stamped too.

The current user comes from `ICurrentUserProvider`. The default `NullCurrentUserProvider` leaves user fields null; register your own provider to populate them, for example from an authenticated principal without adding ASP.NET Core dependencies to Persistence:

```csharp
builder.Services.AddScoped<ICurrentUserProvider, MyCurrentUserProvider>();
builder.Services.ConfigurePersistenceLayer<MyDbContext>();
```

`TimeProvider` is used for timestamps (`TimeProvider.System` is registered when none exists).

Enable query filtering for soft-deleted rows in `OnModelCreating`:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplySoftDeleteQueryFilters();
}
```

Filtered queries omit soft-deleted rows; use `IgnoreQueryFilters()` for administrative/audit queries or read the row explicitly. Soft-deleted rows remain physically present, so unique indexes still include them and cascade/schema migrations must account for that; use filtered unique indexes or design business keys accordingly. Audit `CreatedBy`/`UpdatedBy`/`DeletedBy` values should contain only non-sensitive identifiers.

### 5. Cache — `AddCache`

```csharp
// Bind RedisSettingsBinder from IConfiguration section "redis"
builder.Services.AddCache(builder.Configuration);

// Or configure directly
builder.Services.AddCache(settings =>
{
    settings.UseRedis = false;
});
```

When `UseRedis=true`, `RedisConnectionString` is required and startup/options validation fails clearly if it is missing. The old `IOptions<RedisSettingsBinder>` overload has been removed. `RedisSettingsBinder` and `RedisOptionsSettingsSetup` live in `Crosscutting.Common.Configurations.Redis`; the misspelled `Croscutting.Common.Configurations.Redis` namespace was removed in 3.0.0.

Provides `ICacheService` using **Hybrid Cache** (`GetOrCreateAsync`, `SetAsync`, `RemoveAsync`, `RemoveByTagAsync`) with stampede protection, a local memory tier and an optional Redis distributed tier. With `UseRedis = false` (the default) it falls back to an in-memory distributed cache.

```csharp
var value = await cache.GetOrCreateAsync(
    "products:123",
    ct => LoadProductAsync(123, ct),
    new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(10),
        LocalCacheExpiration = TimeSpan.FromMinutes(2)
    },
    tags: ["products"]);

await cache.RemoveByTagAsync("products");
```

#### Cache key helpers

`CacheKeys` and `CacheKeyBuilder` build deterministic keys with an explicit tenant scope. Segments are trimmed, must be non-empty and cannot contain `:`; a null tenant uses the `global` scope, while a whitespace tenant is rejected:

```csharp
using Crosscutting.Cache.Keys;

var tenantKey = CacheKeys.Create("products", tenantId, "by-id", productId);
// tenantId == "42" -> "products:tenant:42:by-id:123"
// tenantId == null -> "products:global:by-id:123"

var key = new CacheKeyBuilder("catalog")
    .ForTenant(tenantId)
    .Add("category")
    .Add(categoryId)
    .Build();

var tag = CacheKeys.CreateTag("catalog", tenantId);
await cache.RemoveByTagAsync(tag);
```

Tags remain the invalidation mechanism passed to `ICacheService`; `CreateTag` only applies the same tenant/global convention to tag names.

#### Distributed lock

`AddCache` registers `IDistributedLock`. With `UseRedis = true` it is backed by Redis (`lock:` key prefix); with `UseRedis = false` `IsEnabled` is false and acquisition throws `DistributedLockUnavailableException` instead of silently falling back to a non-distributed in-memory lock:

```csharp
using Crosscutting.Cache.Locking;

string lockKey = CacheKeys.Create("jobs", tenantId, "run", jobId.ToString());

await using var handle = await distributedLock.AcquireAsync(
    lockKey,
    leaseTime: TimeSpan.FromSeconds(30),
    timeout: TimeSpan.FromSeconds(5),
    ct);

// Keep this critical section short; do not hold the lock during long I/O.
```

Semantics:

- `leaseTime` must be greater than zero; Redis expires the lock automatically after the lease. There is no automatic renewal, so choose a lease longer than the critical section.
- `timeout` is the maximum time to wait for a free lock; `TimeSpan.Zero` performs a single attempt. `TryAcquireAsync` returns `null` on contention/timeout; the `AcquireAsync` extension throws `TimeoutException`.
- Acquisition is cancellation-aware before and during the wait.
- Disposing the handle is idempotent and releases the lock only when the stored token still matches, so a stale handle cannot delete a lock re-acquired by another owner after lease expiry.
- Lock acquisition/Redis calls are not held inside the handler's long-running I/O; use the lock to guard the minimal critical section.

#### Idempotency store

`AddCache` also registers `IIdempotencyStore` with the cache-backed `CacheIdempotencyStore`. Each key stores the request fingerprint and, once completed, the response snapshot with the configured TTL. Mutations are serialized with the Redis distributed lock when `UseRedis = true`, or with a process-local lock otherwise. A persistence-backed `IIdempotencyStore` can replace it through DI for multi-instance deployments without Redis.

### Domain identity

Reusable domain entities can derive from `EntityBase<TKey>` from `ang-Crosscutting.Domain`:

```csharp
using Crosscutting.Domain.Entities;

public sealed class Order : EntityBase<Guid>
{
    private Order() { }

    public Order(Guid id) : base(id) { }
}
```

Aggregates can derive from `AggregateRoot<TKey>` and raise domain events; pending events are exposed read-only and can be dequeued or cleared when dispatched:

```csharp
using Crosscutting.Domain.Entities;
using Crosscutting.Domain.Events;

public sealed record OrderConfirmed(Guid OrderId) : IDomainEvent;

public sealed class Order : AggregateRoot<Guid>
{
    private Order() { }

    public Order(Guid id) : base(id) { }

    public void Confirm()
    {
        AddDomainEvent(new OrderConfirmed(Id));
    }
}

IReadOnlyList<IDomainEvent> events = order.DequeueDomainEvents();
```

Value objects derive from `ValueObject` and define equality through their components; strongly typed identifiers derive from `StronglyTypedId<TValue>` and support equality, ordering, conversion and JSON round-trips:

```csharp
using Crosscutting.Domain.Primitives;

public sealed class Money : ValueObject
{
    public Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }
    public string Currency { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

public sealed class OrderId : StronglyTypedId<Guid>
{
    public OrderId(Guid value) : base(value) { }
}
```

For EF Core, map a strongly typed identifier with a value converter without adding EF references to `Crosscutting.Domain`:

```csharp
builder.Entity<Order>()
    .Property(order => order.Id)
    .HasConversion(id => id.Value, value => new OrderId(value));
```

EF configuration remains supported through `ConfigurationEntityBase<T>` in `ang-Crosscutting.Persistence`.

### 6. Middleware and endpoints

The production pipeline has an early and a late cross-cutting stage. Keep the stages on either side of routing, CORS, authentication, authorization and antiforgery so security headers and correlation IDs wrap every response, idempotency sees the authenticated user, and rate limiting sees the routed endpoint:

```csharp
var settings = new GlobalSettings()
    .SetRateLimit()
    .SetHealthChecks()
    .SetIdempotency();

app.UseCrosscuttingApiEarly();
// correlation ID, Serilog request logging (when Serilog is configured), security headers, exception handler
// Security headers: X-Frame-Options, nosniff, XSS protection, Referrer-Policy, no-store Cache-Control,
// CSP (report-only) and removal of Server / X-Powered-By headers.

app.UseRouting();
app.UseCors();               // CORS must run after routing and before authentication/authorization
app.UseCrosscuttingApiIdentity();
app.UseAntiforgery();        // antiforgery services are registered by AddCrosscuttingApi

app.UseCrosscuttingApiLate(settings);
// idempotency, rate limiter (after UseRouting for endpoint-specific policies) and /health

app.MapEndpoints();   // maps every registered IEndpoint (optionally into a RouteGroupBuilder)
```

- `UseCrosscuttingApiIdentity()` is the single pipeline stage for the configurable JWT/OIDC authentication and claim-based RBAC described below. It adds authentication middleware only when `Crosscutting:Authentication:Enabled=true` and always marks the pipeline for the `UseCrosscuttingApiLate` fail-fast check. Call it after routing/CORS and before antiforgery and the late stage.
- `UseCrosscuttingApi(settings)` remains available for simple apps without CORS and is equivalent to calling `UseCrosscuttingApiEarly()`, `UseCrosscuttingApiIdentity()` and `UseCrosscuttingApiLate(settings)`. When authentication is enabled it also inserts `UseRouting()` before identity if the consumer did not split the pipeline.
- Security headers and the correlation ID header are re-applied when the exception handler clears and rewrites the response, and are present on short-circuited responses (idempotency `400`/`409`/`503`/replay, rate limiter `429`, health checks and ProblemDetails errors).
- `UseCrosscuttingApiEarly()` adds Serilog request logging only when the host configured Serilog (`UseCrosscuttingLogging()`/`UseSerilog(...)`); it never replaces the host `ILoggerFactory`.

`UseCrosscuttingApi` accepts or generates an HTTP correlation ID:

- Reads `X-Correlation-Id` (configurable through `CorrelationIdOptions.HeaderName`).
- Rejects missing, duplicate, oversized or unsafe header values and generates a 32-character GUID string.
- Echoes the final ID in the response header.
- Exposes it through `HttpContext.Items`, `CorrelationContext.Current`, the Serilog `CorrelationId` property and `ProblemDetails` as `correlationId`.
- Reuses the active OpenTelemetry trace ID when no valid HTTP header is supplied.

`AddCrosscuttingApi(configuration, settings)` binds `CorrelationIdOptions` from the `CorrelationIdOptions` configuration section and validates it on startup.

#### Configurable authentication and authorization

Both features are driven only by configuration; no code changes are needed per environment. They are **disabled by default**:

```json
{
  "Crosscutting": {
    "Authentication": {
      "Enabled": false,
      "Authority": "https://issuer.example.com",
      "Audience": "orders-api",
      "RequireHttpsMetadata": true,
      "RoleClaimType": "role",
      "NameClaimType": "name",
      "AllowDisabledInProduction": false
    },
    "Authorization": {
      "Enabled": false,
      "PermissionClaimType": "permission"
    }
  }
}
```

| Setting | Default | Rules |
|---|---|---|
| `Authentication:Enabled` | `false` | When `true`, `Authority` must be an absolute HTTP(S) URL and `Audience` must be non-empty; startup fails otherwise. |
| `Authentication:AllowDisabledInProduction` | `false` | In Production, starting with authentication disabled fails fast unless this is explicitly `true`. |
| `Authentication:RequireHttpsMetadata` | `true` | Keep `true` outside local development; OIDC metadata is fetched from `Authority`. |
| `Authentication:RoleClaimType` / `NameClaimType` | `role` / `name` | Claim types used for roles and display name; blank values fail startup. |
| `Authorization:Enabled` | `false` | Requires `Authentication:Enabled=true`; startup fails if authorization is enabled while authentication is disabled. |
| `Authorization:PermissionClaimType` | `permission` | Claim type carrying permissions; blank values fail startup. |

Runtime semantics:

- **Disabled authentication**: `ICurrentUser` resolves to `AnonymousCurrentUser` (`IsAuthenticated=false`, null ids, empty roles/permissions). `[Authorize]` metadata never produces `401`/`403` because authorization uses a permissive result handler; protected handlers execute as anonymous. Non-Production starts with a warning listing the disabled capabilities.
- **Authentication enabled, authorization disabled**: missing or invalid tokens return `401`; a valid token executes protected endpoints without RBAC permission checks, and `permission:<name>` policies only require an authenticated user. Anonymous calls to those endpoints still return `401`.
- **Both enabled**: JwtBearer validates issuer, audience, signature and expiry using `Authority` metadata (`MapInboundClaims=false`). `[Authorize(Policy="permission:orders.read")]` returns `403` when the authenticated user lacks the claim and executes the handler when it is present. Standard `[Authorize]` and `[Authorize(Roles="admin")]` keep ASP.NET Core semantics using the configured `RoleClaimType`.
- `UseCrosscuttingApiLate` throws an actionable `InvalidOperationException` at startup if authentication is enabled and `UseCrosscuttingApiIdentity()` was not called.
- `ICurrentUser` (in `Crosscutting.Common.Identity`) exposes `IsAuthenticated`, `UserId`, `UserName`, `TenantId`, `Roles`, `Permissions`, `IsInRole` and `HasPermission`. It maps `sub`/`NameIdentifier`, configured `NameClaimType`/`name`, `tenant_id`/`tid`, configured role claim type and configured permission claim type. Auditing keeps `ICurrentUserProvider`; adapt it to `ICurrentUser` when you want the same claims there.
- Idempotency keys continue to scope by `tenant_id`/`tid` and `NameIdentifier`/`sub`, so they vary by user and tenant once tokens are validated.

#### Idempotent HTTP requests

Enable `SetIdempotency()` in both `AddCrosscuttingApi`/`UseCrosscuttingApi` settings and register a store (`AddCache` provides the cache-backed one; otherwise `IIdempotencyStore` can be registered separately). Mutating requests (`POST`, `PUT`, `PATCH`, `DELETE` by default) that send an `Idempotency-Key` header are protected:

- The first request reserves the key, executes the handler and stores the status code, content type and body snapshot. Responses with status `>= 500` are not stored and release the key so the client can retry.
- A repeated request with the same key, scope and request fingerprint (method, path, query and body) replays the stored status code, content type and body without running the handler again.
- Reusing a key with a different payload returns `409 Conflict`; a concurrent duplicate while the first request is still running also returns `409 Conflict`.
- Keys are scoped by tenant and user claims (`tenant_id`/`tid` and `NameIdentifier`/`sub` by default) through `IIdempotencyScopeProvider`.
- Missing, empty, duplicate or longer-than-`MaxKeyLength` keys return `400 Bad Request`. Missing or failing storage returns `503 Service Unavailable`.
- `IdempotencyOptions` binds from configuration and validates `HeaderName`, `MaxKeyLength` (1–1024, default 255), `TimeToLive` (default 24 h) and `MutatingMethods`.

```csharp
builder.Services.AddCrosscuttingApi(builder.Configuration, settings => settings.SetIdempotency());
builder.Services.AddCache(builder.Configuration); // registers IIdempotencyStore

var settings = new GlobalSettings().SetIdempotency();
app.UseCrosscuttingApiEarly();
app.UseRouting();
app.UseCrosscuttingApiIdentity();      // JWT/OIDC authentication and RBAC middleware when enabled by configuration
app.UseCrosscuttingApiLate(settings);  // idempotency runs after authentication so user/tenant claims are available
app.MapEndpoints();
```

The application logging behavior defaults to metadata-only logging. Payload logging remains opt-in:

```csharp
services.AddApplicationCrosscutting(
    typeof(SomeCommand).Assembly,
    logging =>
    {
        logging.LogPayloads = true;
        logging.MaxPayloadLength = 2048;
    });
```

When payload logging is enabled, serialized request/response bodies are truncated and must not contain sensitive values; keep it disabled or add redaction for production payloads.

## Solution layout

| Directory | Assembly | Notes |
|---|---|---|
| `Croscutting.Common/` | `Crosscutting.Common` | Directory name is misspelled on purpose — renaming breaks CI `PROJECT_PATH` and `ProjectReference` paths |
| `Crosscutting.Base/` | `Crosscutting.Application` | Directory and assembly names intentionally differ |
| `Crosscutting.Application.Caching/` | `Crosscutting.Application.Caching` | Optional bridge package between Application and Cache |
| `Crosscutting.Api/` | `Crosscutting.Api` | `Microsoft.NET.Sdk` + explicit `FrameworkReference: Microsoft.AspNetCore.App` |
| `Crosscutting.Cache/`, `Crosscutting.Persistence*/` | same as directory | Published EF Core and caching packages |
| `Crosscutting.Domain/` | `Crosscutting.Domain` | Published pure domain package (`ang-Crosscutting.Domain`); no EF Core dependency |
| `Crosscutting.Tests/` | `Crosscutting.Tests` | MSTest test suite; not published |

## Building and testing

```bash
dotnet restore Crosscutting.slnx
dotnet test Crosscutting.slnx -c Release --no-restore
dotnet build Crosscutting.slnx              # gate: 0 errors, 0 warnings (NU1902/NU1903 count as regressions)
dotnet build Crosscutting.slnx -c Release   # required before publishing
```

The `Crosscutting.Tests` project uses MSTest plus EF InMemory. Redis container tests use Testcontainers and run on GitHub Ubuntu runners; local runs skip/inconclusive that test when Docker is unavailable.

- `ci.yml` validates pull requests with Release build, `dotnet format --verify-no-changes`, tests plus coverage report, vulnerable-package audit, and package validation.
- Package validation compares against the published NuGet baseline `3.0.0` for all eight published packages, including `ang-Crosscutting.Application.Caching`.
- Eight GitHub Actions workflows (`.github/workflows/`) build one project each on pushes to `main` that touch the project directory or its dependencies (`dotnet-version: 10.0.x`).
- Packages are published to NuGet **only from tags `v*`**: the version comes from the tag, and publishing uses **Trusted Publishing (OIDC)** — the job requests `id-token: write` and `NuGet/login@v1` exchanges the GitHub OIDC token for a short-lived API key (1 h, single use). Requires a Trusted Publishing policy on nuget.org per workflow file, plus the `NUGET_USER` secret (nuget.org profile name, not email). No long-lived API keys are stored.

## Notable version pins

- Platform packages (`Microsoft.Extensions.*`, EF Core) stay on the **10.0.x** line — 11.x is the .NET 11 line, not a drop-in upgrade.
- **MediatR is pinned to 12.5.0**: from 13.0.0 it moved to a commercial license (LuckyPennySoftware, license key required at runtime); 12.5.0 is Apache-2.0.
- `KubernetesClient`, `YamlDotNet` and `System.Text.Json` are pinned in `Crosscutting.Api` to versions that fix known advisories (NU1902/NU1903) — do not "clean them up" without checking.

## Contributing and security

See [CONTRIBUTING.md](CONTRIBUTING.md) for local gates and the pull-request workflow, [SECURITY.md](SECURITY.md) for private vulnerability reporting, and [CHANGELOG.md](CHANGELOG.md) for release notes.

## License

GPL-3.0 — see [LICENSE](LICENSE).
