# EuroTrade Cloud — Tenant Isolation Strategy

## 1. Overview

EuroTrade Cloud uses logical tenant isolation within a shared application and PostgreSQL database.

Tenant isolation is enforced through authenticated identity, application authorization policies and tenant-scoped database operations.

The current implementation focuses on order processing and its supporting messaging infrastructure.

---

## 2. Authentication and Authorization

Microsoft Entra ID provides API authentication. ASP.NET Core authorization policies determine whether the authenticated caller can perform order operations.

| Policy         | Required scope |
| -------------- | -------------- |
| `Orders.Read`  | `Orders.Read`  |
| `Orders.Write` | `Orders.Write` |

Both policies require an authenticated principal and a valid, non-empty `tenant_id` claim.

Authentication alone does not grant access to tenant-owned resources.

---

## 3. Tenant Context

`HttpTenantContext` implements `ITenantContext` and obtains the tenant identifier from the authenticated principal's `tenant_id` claim.

```text
Authenticated Principal
        |
        v
Authorization Policy
        |
        v
HttpTenantContext
        |
        v
Application Service
        |
        v
Tenant-scoped Data Access
```

Missing or invalid tenant claims prevent authorized access to order operations.

The application derives tenant ownership from the authenticated identity rather than accepting an arbitrary tenant identifier from the request body.

---

## 4. Database Isolation

Orders contain a `TenantId` property identifying their owning tenant.

`EfOrderRepository` retrieves orders using both the authorized tenant identifier and the order identifier.

The resulting query applies the following constraints:

```sql
WHERE TenantId = @TenantId
AND Id = @OrderId
```

An order belonging to another tenant is not returned, even when the caller knows its identifier.

Order idempotency is also tenant-scoped. `EfOrderWriter` checks existing idempotency records using both `TenantId` and `IdempotencyKey`.

Different tenants can therefore use the same idempotency key without sharing order records.

The current implementation relies on application-level tenant isolation rather than PostgreSQL Row-Level Security or separate databases.

---

## 5. Messaging and Background Processing

Tenant ownership must remain associated with business events during asynchronous processing.

Order creation persists the order and its corresponding event within the same PostgreSQL transaction through the transactional outbox.

Durable inbox records support duplicate-message detection.

Future consumers that modify tenant-owned resources must validate resource ownership before performing business operations. Message identifiers and tenant identifiers alone must not be treated as authorization.

---

## 6. Verification

Automated authorization and tenant-isolation tests validate access restrictions.

The required isolation scenarios include:

| Scenario                                            | Expected behavior            |
| --------------------------------------------------- | ---------------------------- |
| Authorized access to an owned order                 | Access permitted             |
| Request for another tenant's order                  | No order data returned       |
| Missing tenant claim                                | Access denied                |
| Invalid tenant claim                                | Access denied                |
| Missing required permission scope                   | Access denied                |
| Repeated idempotency key within the same tenant     | No additional order created  |
| Identical idempotency keys across different tenants | Independent order processing |

Tenant isolation must remain covered by automated tests as new business capabilities are introduced.

---

## 7. Limitations and Future Development

Logical isolation within a shared database reduces infrastructure complexity and operational cost but requires consistent tenant enforcement throughout the application.

PostgreSQL Row-Level Security may be evaluated as an additional defense-in-depth mechanism.

Schema-per-tenant or database-per-tenant models may be considered if future regulatory, security or operational requirements justify stronger isolation.

Future document storage, caching, administrative operations and business audit records must preserve tenant ownership and enforce explicit authorization.

Privileged cross-tenant access must use separate authorization controls and appropriate audit records.

These capabilities are not part of the current order-processing implementation.

---

## 8. Related Documentation

- [Architecture overview](overview.md)
- [Component architecture](component.md)
- [Identity architecture](identity.md)
- [Non-functional requirements](nfrs.md)
- [Tenant isolation architecture decision](../adr/0004-tenant-isolation.md)
- [Threat model](../threat-model/overview.md)
- [Testing strategy](../testing/strategy.md)
