# EuroTrade Cloud — Testing Strategy

## 1. Overview

EuroTrade Cloud uses automated testing to validate domain behavior, architectural boundaries, database consistency, API authorization and asynchronous message processing.

The solution contains unit, architecture, integration and end-to-end tests. Performance and recovery tests are maintained separately.

Testing focuses on the reliability of order processing, tenant isolation and the transactional outbox.

---

## 2. Automated Test Coverage

| Test level   | Scope                                                                             |
| ------------ | --------------------------------------------------------------------------------- |
| Unit         | Order validation, application services and cancellation behavior                  |
| Architecture | Dependency rules between Domain, Application, Infrastructure and API              |
| Integration  | PostgreSQL persistence, transactions, concurrency and messaging behavior          |
| End-to-end   | HTTP endpoints, authorization, tenant isolation, idempotency and event processing |
| Performance  | API smoke tests, load testing and Kubernetes recovery                             |

The architecture tests verify that Domain and Application remain independent of infrastructure and API implementation details.

---

## 3. Database and Messaging Tests

PostgreSQL integration tests validate:

- Atomic persistence of orders, outbox events and idempotency records.
- Transaction rollback when persistence fails.
- Concurrent requests using the same tenant and idempotency key.
- Concurrent outbox processing using `FOR UPDATE SKIP LOCKED`.
- Inbox deduplication under concurrent processing.

Messaging tests also cover retry behavior and Service Bus message settlement.

The end-to-end suite verifies that an order can be created, its outbox event published and the corresponding inbox record persisted.

The application uses at-least-once message delivery. Tests therefore focus on deduplication and consistent persistence rather than assuming messages are delivered exactly once.

---

## 4. API and Tenant Isolation

End-to-end tests validate the implemented order endpoints:

| Endpoint                    | Verification                                     |
| --------------------------- | ------------------------------------------------ |
| `POST /api/orders`          | Order creation, validation and idempotency       |
| `GET /api/orders/{orderId}` | Retrieval and tenant-scoped access               |
| `/health/live`              | Application liveness                             |
| `/health/ready`             | Application readiness with database connectivity |

Authorization tests cover unauthenticated requests, missing scopes and invalid tenant claims.

Cross-tenant tests verify that a tenant cannot retrieve an order belonging to another tenant, even when the caller has the required read scope.

---

## 5. Test Environments

Unit and architecture tests do not require Azure infrastructure.

Integration tests use PostgreSQL through Testcontainers or a configured test database. Some PostgreSQL-specific tests require the `EUROTRADE_TEST_POSTGRES` environment variable and return without executing their assertions when it is absent.

End-to-end tests exercise the ASP.NET application using a test host and local dependencies rather than a deployed Azure environment.

Tests involving containers require a working Docker environment.

---

## 6. Local Execution

From the repository root, restore and build the solution:

```powershell
dotnet tool restore
dotnet restore EuroTrade-Cloud.sln
dotnet build EuroTrade-Cloud.sln --configuration Release
```

With Docker running, execute the automated tests:

```powershell
dotnet test EuroTrade-Cloud.sln --configuration Release --no-build
```

To use the PostgreSQL instance defined in Docker Compose:

```powershell
docker compose up -d postgres
```

The database container can be removed after testing:

```powershell
docker compose down --volumes
```

The final command removes the Compose-managed database volume and should only be used when its data is no longer needed.

---

## 7. Continuous Integration

The GitHub Actions CI workflow runs on pushes and pull requests targeting `main`.

The workflow:

1. Restores .NET tools and dependencies.
2. Builds the solution in Release mode with warnings treated as errors.
3. Starts PostgreSQL through Docker Compose.
4. Applies Entity Framework Core migrations.
5. Executes the automated test suite.
6. Uploads test results and removes the database container.

Failed builds, migrations or tests prevent successful CI validation.

Release generation repeats build, migration and test validation before publishing artifacts.

---

## 8. Performance and Recovery Validation

The repository includes k6 smoke and load tests, together with a Kubernetes recovery script.

A recorded Azure test used two AKS replicas and a maximum of 25 virtual users over a four-minute load window.

The results included:

| Measurement       | Recorded result                  |
| ----------------- | -------------------------------- |
| HTTP requests     | 7,930                            |
| HTTP failure rate | 0%                               |
| Throughput        | Approximately 33 requests/second |
| p95 latency       | 113.84 ms                        |
| p99 latency       | 163.55 ms                        |
| Pod recovery      | 12.12 seconds                    |

These results describe the tested workload and environment. They do not establish maximum system capacity or long-term production availability.

---

## 9. Limitations and Further Validation

The automated suite validates the current order-processing implementation. It does not provide complete coverage for future inventory, payment or fulfillment services.

Further validation would be required for production-scale capacity, sustained availability, disaster recovery, security penetration testing and multi-service workflows.

Tests should be updated alongside architectural changes, new features and identified production risks.

---

## 10. Related Documentation

- [Service level objectives](slo.md)
- [Architecture overview](../architecture/overview.md)
- [Component architecture](../architecture/component.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Release process](../release/release-process.md)
- [Operational runbooks](../runbooks/overview.md)
