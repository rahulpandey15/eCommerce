# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

All projects target .NET 10. Run from the repository root.

```bash
dotnet build eCommerce.slnx
dotnet format eCommerce.slnx                      # no custom analyzer or .editorconfig rules

dotnet run --project eCommerce.API --launch-profile https     # https://localhost:7188/swagger, http://localhost:5285
dotnet run --project eCommerce.UI --launch-profile https      # https://localhost:7062
DOTNET_ENVIRONMENT=Development dotnet run --project eCommerce.Messaging.Worker

# EF Core: the context lives in Infrastructure, the API is the startup project
dotnet ef migrations add <Name> --project eCommerce.Infrastructure --startup-project eCommerce.API
dotnet ef database update --project eCommerce.Infrastructure --startup-project eCommerce.API

docker compose up -d redis seq                    # local dependencies
docker compose up -d --build                      # redis, seq, API, UI
```

There are no test projects yet (the `/test/` solution folder is empty).

### Local dependencies

- SQL Server on `127.0.0.1,1433`, database `ECommerceDb`. It is **not** in `docker-compose.yml`. The API also needs it at startup for Hangfire (dashboard at `/hangfire`).
- Redis on `127.0.0.1:6379`, hardcoded in both the API and Worker `Program.cs`. It backs access-token session revocation.
- Seq on `http://localhost:5341`.
- Azure Service Bus: set `AzureServiceBus:ConnectionString` (or `FullyQualifiedNamespace`, which uses `DefaultAzureCredential`) for the Worker. It is empty in the committed settings.

## Architecture

Layered solution with two backend hosts (API and Worker) and a separate MVC front end.

- `eCommerce.Domain`: domain objects and repository interfaces. No project references.
- `eCommerce.Application`: service interfaces and implementations, DTOs, Hangfire job classes, integration event contracts. References Domain only.
- `eCommerce.Infrastructure`: `AppDbContext`, EF entities, configurations, migrations, repositories, outbox, Service Bus, Hangfire.
- `eCommerce.API` and `eCommerce.Messaging.Worker`: composition roots. Both call `AddApplication()` and `AddInfrastructure(connectionString)`; the Worker passes `addHangfire: false`. Service Bus services are registered directly in the Worker's `Program.cs`.
- `eCommerce.UI`: MVC app with no project references. It talks to the API over HTTP through the named client `eCommerceApi` (config key `eCommerceAPI:BaseAddress`).

### Data flow

Controller → service → repository. Types are converted at each boundary by extension methods: DTO ↔ domain object in `Application/Mappers`, domain object ↔ EF entity in `Infrastructure/Persistence/Mappers`. Some read-only report endpoints in `CategoryController` and `ProductController` skip the layers and query `AppDbContext` directly.

Entities deriving from `AuditableEntity` get their audit column configuration automatically. `CreatedBy` is required and nothing fills it in globally, so each insert path must set it.

### API request pipeline

- `CommonResponseMiddleware` buffers every response and wraps `application/json` bodies in `{ Success, Message, Data }`. Controllers return raw objects. Clients receive the envelope.
- JWTs must carry a `sid` claim, which is checked against Redis on every request for revocation (`ITokenRevocationService`).
- `UserContextMiddleware` copies the token's email claim into a `LoggedInUserName` request header, which `ICurrentUserService` reads. It therefore works only inside an authenticated HTTP request.
- `UserController` is routed at `/User`; the other controllers are under `/api/...`.

### Order messaging (outbox)

1. `OrderRepository.CreateAsync` saves the order and an `OutboxMessages` row (through `IOutboxWriter`) in one transaction. `POST /api/Order` returns 202.
2. `OutboxPublisherService` claims batches with `UPDLOCK, READPAST` and publishes them to the Service Bus queue, with exponential backoff and dead-lettering after `MaxAttempts`. **Its registration is currently commented out in the Worker's `Program.cs`**, so outbox rows are written but not published.
3. `OrderEventProcessor` consumes the queue, deduplicates on `ProcessedIntegrationEvents`, and runs every registered `IOrderCreatedAction` inside one DB transaction. Actions add to the shared `AppDbContext` and do not call `SaveChanges`; the processor does that.

To add a reaction to an order, implement `IOrderCreatedAction` and register it in the Worker. `AdvancedMessagingExamples.cs` is reference sample code.

### Order saga (orchestration demo)

`POST /api/saga/orders` is separate from `POST /api/Order` and writes no outbox event. `OrderSagaOrchestrator` (`eCommerce.API/Sagas`) runs each `ISagaStep` as its own local transaction, in the registration order in `eCommerce.API/ServiceRegistration.cs`, and compensates completed steps in reverse on failure. A failing step is not compensated, so each `ExecuteAsync` must be all-or-nothing. Saga state and history are stored in `OrderSagas` and `OrderSagaLogEntries`. The orchestrator commits each step in the same transaction as that state, so steps must not open their own transaction. Nothing resumes a saga interrupted by a crash. `eCommerce.API.http` holds the demo requests.

## Docker caveats

`README.Docker.md` describes the Compose setup, but the current code does not fully match it:

- Compose sets `Api__BaseUrl` for the UI, while the UI reads `eCommerceAPI:BaseAddress`.
- The hardcoded Redis address does not reach the `redis` container from inside the API container.
- Serilog sinks and Seq are configured only in `appsettings.Development.json`, and containers default to `Production`.
- The Worker has no Dockerfile or Compose service.
