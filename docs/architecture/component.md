# EuroTrade Cloud — Component Architecture

## 1. Application Structure

The application is organized into four C# projects:

- `EuroTrade.Domain`
- `EuroTrade.Application`
- `EuroTrade.Infrastructure`
- `EuroTrade.Api`

The domain contains business rules without dependencies on database, messaging or Azure technologies. The application layer defines use cases and interfaces, while infrastructure provides their implementations.

The API handles HTTP requests, authorization and dependency injection. Architecture tests enforce project dependency boundaries.

---

## 2. Domain

The `Order` entity represents an order belonging to a tenant, customer and product.

Order creation requires valid identifiers and a positive quantity. New orders start in the `Pending` state.

The domain defines four order statuses: `Pending`, `Confirmed`, `Fulfilled` and `Cancelled`. The current domain implementation supports confirmation of pending orders. Further lifecycle operations remain part of the planned development.

---

## 3. Application

`CreateOrderService` validates the idempotency key, obtains the tenant context, creates the order and constructs an `OrderCreated` event.

Persistence is delegated to `IOrderWriter`, which allows the application to remain independent of Entity Framework Core.

`GetOrderService` retrieves an order through `IOrderRepository`, using both the authorized tenant identifier and the order identifier.

Messaging and tenant context are accessed through `IEventBus`, `IEventConsumer` and `ITenantContext`.

---

## 4. API

The ASP.NET Core API exposes the following order endpoints:

| Method | Endpoint                | Purpose           |
| ------ | ----------------------- | ----------------- |
| POST   | `/api/orders`           | Create an order   |
| GET    | `/api/orders/{orderId}` | Retrieve an order |

Order creation requires an `Idempotency-Key` header. Invalid requests return HTTP 400, conflicting idempotency requests return HTTP 409, and unavailable orders return HTTP 404.

Read and write operations use separate authorization policies.

The API also exposes `/health/live` and `/health/ready`. Liveness checks the application process, while readiness checks database connectivity.

---

## 5. Persistence

`OrdersDbContext` manages persistence through Entity Framework Core and PostgreSQL.

`EfOrderWriter` handles order creation and the associated outbox and idempotency records. `EfOrderRepository` handles tenant-scoped order retrieval.

Database schema changes are maintained through EF Core migrations.

The idempotency mechanism prevents repeated requests with the same tenant and idempotency key from creating additional orders.

---

## 6. Transactional Outbox

Order persistence and the corresponding outbox event are committed within the same database transaction.

`OutboxPublisher` processes pending events in batches of up to 20 messages. PostgreSQL row locking through `FOR UPDATE SKIP LOCKED` allows multiple application replicas to claim different batches without processing the same locked records concurrently.

Failed publication attempts are retried with configurable delays. Messages that cannot be processed or exceed the retry limit are marked as failed.

A database transaction remains open while the selected batch is published. This simplifies concurrent batch ownership but increases the duration of database locks when broker communication is slow.

Message publication and database updates are not atomic across PostgreSQL and Service Bus. Duplicate publication remains possible.

---

## 7. Messaging and Inbox

`AzureServiceBusEventBus` implements message publication through Azure Service Bus.

`AzureServiceBusOrderProcessor` handles incoming Service Bus messages. `InboxMessageStore` maintains durable processing records to support duplicate-message detection.

An in-memory messaging implementation is available for local development and testing.

The application assumes at-least-once delivery rather than relying on exactly-once messaging guarantees.

---

## 8. Tenant Isolation

`HttpTenantContext` provides tenant information to application services.

Order authorization is handled through policies defined in `OrderAuthorization`. Tenant-scoped repository operations use the authorized tenant identifier when retrieving data.

Authentication alone does not grant access to another tenant's resources.

Further details are documented in [Tenant Isolation](tenant-isolation.md).

---

## 9. Observability

OpenTelemetry is configured in the API and used to collect application traces and metrics.

Trace context is retained in outbox records and restored during event publication.

`EuroTradeMetrics` provides application-specific metrics covering order creation, outbox backlog, publication failures, duplicate messages and processing duration.

Telemetry can be exported to Azure Monitor and Application Insights.

---

## 10. Testing

The test suite covers domain rules, application use cases, architecture dependencies, API authorization, tenant isolation and messaging behavior.

PostgreSQL integration tests use Testcontainers to verify transaction rollback, concurrent outbox processing, order idempotency and inbox concurrency.

End-to-end tests exercise the order API and supporting application components.

See the [Testing Strategy](../testing/strategy.md) for additional details.

---

## 11. Planned Components

Inventory reservation, payment simulation and fulfillment are planned extensions to the current order-processing application.

Persistent saga state and compensating operations will be considered when implementing these workflows.

Separate Tenant, Catalog and Fulfillment services remain architectural options rather than currently deployed components. Independent deployment should be introduced when operational requirements justify the additional complexity.
