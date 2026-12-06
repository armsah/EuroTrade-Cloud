# EuroTrade Cloud — Architecture Overview

## 1. Purpose

EuroTrade Cloud is a multi-tenant B2B order-processing application built with .NET and Azure. It focuses on reliable order persistence, asynchronous messaging, tenant isolation and operational visibility.

The current implementation centers on order processing. Inventory reservation, payment processing and fulfillment are planned extensions rather than completed services.

The architecture is designed for production-oriented engineering practices, but the Azure demo environment is cost-optimized and does not provide production-level high availability.

---

## 2. Current Architecture

The application follows Clean Architecture, with four projects organized around distinct responsibilities:

- **Domain** contains order entities and business rules.
- **Application** coordinates use cases and defines interfaces.
- **Infrastructure** implements PostgreSQL persistence, messaging and external integrations.
- **API** exposes HTTP endpoints and handles incoming requests.

Dependencies are structured to keep business rules independent of infrastructure. Architecture tests check these boundaries.

PostgreSQL provides transactional storage. Azure Service Bus supports asynchronous communication. Terraform provisions Azure resources, while Helm manages Kubernetes deployment configuration.

---

## 3. Order Processing and Messaging

Order creation and event publication are coordinated through a transactional outbox.

When an order is created, the application writes the order and its outbox event within the same database transaction. A background publisher subsequently sends pending events to Azure Service Bus.

This avoids requiring a distributed transaction between PostgreSQL and the message broker. It does not provide exactly-once delivery: a message can be published more than once if the publisher fails after sending it but before recording completion.

Consumers therefore use durable inbox records and idempotent processing to handle duplicate delivery. PostgreSQL concurrency controls protect operations that may be executed simultaneously.

Integration tests exercise transaction rollback, concurrent outbox processing and duplicate-message handling against PostgreSQL.

---

## 4. Tenant Isolation and Security

Microsoft Entra ID provides authentication. The application evaluates tenant authorization before accessing tenant-scoped resources.

Tenant ownership is established through trusted application context rather than accepting a tenant identifier as proof of access.

Azure Workload Identity and role-based access control provide access to Azure resources without embedding long-lived credentials in application containers. Key Vault supports secret management.

The Kubernetes configuration applies container security restrictions, including non-root execution and disabled privilege escalation.

---

## 5. Deployment and Observability

The Azure deployment uses AKS, PostgreSQL, Service Bus, Azure Container Registry, Key Vault and monitoring resources.

Infrastructure definitions are maintained in `infra/`, and Kubernetes deployment templates are maintained in `deploy/helm/eurotrade/`.

OpenTelemetry supports distributed tracing and application metrics. Trace context is retained across the outbox boundary to help correlate background message publication with the original request.

Operational monitoring includes outbox publication failures, pending messages, duplicate processing and message processing duration.

The demo infrastructure is intended to be provisioned when needed and removed afterward to limit recurring costs.

---

## 6. Planned Evolution

The next functional milestone is to extend the order lifecycle with inventory reservation, payment processing and fulfillment.

These workflows may require persistent saga state and compensating actions when a multi-step operation cannot complete.

The current application does not need to be split into multiple independently deployed services solely to introduce these capabilities. Service extraction should be considered when scaling, deployment frequency, team ownership or failure isolation provides a practical reason.

A continuously operated production deployment would also require additional availability, recovery, capacity and operational validation.

---

## 7. Related Documentation

- [Component architecture](component.md)
- [Container architecture](container.md)
- [System context](context.md)
- [Tenant isolation](tenant-isolation.md)
- [Architecture decisions](../adr/)
- [Testing strategy](../testing/strategy.md)
- [Operational runbooks](../runbooks/overview.md)
