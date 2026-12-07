# ADR-0003: Choose PostgreSQL for Transactional Data

## Status

Accepted

## Date

2026-08-16

## Context

EuroTrade Cloud requires a relational database that supports ACID transactions, data integrity, concurrent operations and reliable persistence.

The order-processing workflow requires atomic persistence of business data, outbox messages and idempotency records.

PostgreSQL, Azure SQL Database and Cosmos DB were considered.

## Decision

Use PostgreSQL as the primary transactional database and Entity Framework Core for application persistence.

Azure Database for PostgreSQL provides the managed database infrastructure. Local development uses containerized PostgreSQL.

Database infrastructure is managed through Terraform, while schema changes are managed through EF Core migrations.

## Alternatives Considered

### Azure SQL Database

Azure SQL provides mature relational capabilities, managed infrastructure and strong integration with .NET and Entity Framework Core.

It remains a viable alternative but offers no decisive advantage for the current workload.

### Cosmos DB

Cosmos DB provides distributed document storage and horizontal scalability.

The current relational data model and transactional requirements do not justify introducing a distributed NoSQL database.

### PostgreSQL

PostgreSQL provides ACID transactions, relational constraints, indexing, concurrency control and strong EF Core integration.

Its support for local development and managed Azure deployment makes it suitable for the project's technical and operational requirements.

## Rationale

PostgreSQL supports the transactional outbox pattern by allowing orders, outbox messages and idempotency records to be committed within the same database transaction.

If the transaction fails, all associated changes are rolled back. Message publication occurs separately after the transaction commits.

Database constraints and row-level locking support concurrent operations, duplicate protection and outbox processing.

Tenant-owned records contain a `TenantId`. Application authorization and tenant-scoped queries enforce logical isolation within the shared database.

Integration tests use Testcontainers to validate persistence, transaction behavior and concurrency against PostgreSQL.

## Consequences

PostgreSQL requires controlled schema migrations, connection management, query optimization and capacity planning.

Shared-database tenant isolation depends on consistent application-level authorization and data-access constraints.

Database performance should be evaluated through query execution time, transaction duration, lock contention and application latency.

The demonstration environment uses a cost-optimized database configuration with restricted network access.

Production deployments would require additional availability, backup and recovery validation.

Database credentials must remain outside source control, and database access must follow least-privilege principles.

## Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Component architecture](../architecture/component.md)
- [Network architecture](../architecture/network.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [ADR-0002: Messaging platform](0002-service-bus-vs-event-hubs.md)
- [ADR-0004: Tenant isolation](0004-tenant-isolation.md)
