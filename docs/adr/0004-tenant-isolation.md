# ADR-0004: Choose Logical Tenant Isolation in a Shared PostgreSQL Database

## Status

Accepted

## Date

2026-08-16

## Context

EuroTrade Cloud requires tenant isolation within a shared application platform.

The isolation model must balance data security, operational complexity, scalability and infrastructure cost.

Three approaches were considered: shared-database logical isolation, schema-per-tenant and database-per-tenant.

## Decision

Use logical tenant isolation within a shared PostgreSQL database.

Tenant-owned records contain a `TenantId`. Application authorization and tenant-scoped database operations enforce tenant boundaries.

Tenant context is derived from the authenticated principal rather than client-supplied request data.

## Alternatives Considered

### Shared Database

A shared database provides a simple relational model, lower infrastructure costs and centralized schema management.

The primary risk is unintended cross-tenant access if application authorization or database filtering is implemented incorrectly.

### Schema-per-Tenant

Separate schemas provide stronger logical separation but increase migration, connection and schema management complexity.

This approach is not justified by the current application requirements.

### Database-per-Tenant

Separate databases provide stronger isolation and support tenant-specific backup and recovery.

The additional infrastructure cost, provisioning requirements and migration complexity make this approach unsuitable for the current demonstration environment.

## Rationale

Shared-database isolation satisfies the current order-processing requirements without introducing unnecessary infrastructure complexity.

Microsoft Entra ID, ASP.NET Core authorization policies and tenant-scoped repository operations establish the application-level security boundary.

Order idempotency is scoped by tenant identity, and automated tests validate cross-tenant access restrictions.

The implementation does not currently use PostgreSQL Row-Level Security.

## Consequences

Tenant isolation depends on consistent authorization and ownership checks across application and persistence boundaries.

Shared infrastructure increases the potential impact of an isolation failure.

New business capabilities, asynchronous consumers, document storage and caching must preserve tenant ownership.

Privileged cross-tenant operations require separate authorization controls and audit records.

PostgreSQL Row-Level Security, separate schemas or dedicated databases may be evaluated if regulatory requirements, data residency, customer-specific recovery objectives or workload characteristics justify stronger isolation.

Changes to the selected isolation model require a superseding ADR.

## Related Documentation

- [Tenant isolation strategy](../architecture/tenant-isolation.md)
- [Identity architecture](../architecture/identity.md)
- [Architecture overview](../architecture/overview.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Threat model](../threat-model/overview.md)
- [ADR-0002: Messaging platform](0002-service-bus-vs-event-hubs.md)
- [ADR-0003: PostgreSQL database](0003-postgresql-database.md)
