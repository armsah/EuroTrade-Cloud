# EuroTrade Cloud — Container Architecture

## 1. Purpose

This document describes the deployment architecture of EuroTrade Cloud, including the application container, data storage, messaging and supporting Azure resources.

The current implementation uses a single deployable ASP.NET Core application with background messaging workers. Additional business capabilities may be separated into independently deployable services as the platform evolves.

---

## 2. Container Overview

```text
                  API Client
                      |
                      v
              EuroTrade.Api (AKS)
                      |
          +-----------+-----------+
          |                       |
          v                       v
      PostgreSQL          Azure Service Bus
```

Microsoft Entra ID provides client authentication. Azure Workload Identity provides application access to Azure resources.

Azure Container Registry stores application images, Key Vault supports secret management, and Azure Monitor provides operational visibility.

---

## 3. Application Container

The application container hosts the ASP.NET Core API and its background processing components.

The four C# projects are compiled into the same deployable application:

- `EuroTrade.Api`
- `EuroTrade.Application`
- `EuroTrade.Domain`
- `EuroTrade.Infrastructure`

These projects represent logical application boundaries rather than separate containers.

The application handles order creation, order retrieval, tenant authorization, database persistence and asynchronous message processing.

---

## 4. PostgreSQL

PostgreSQL provides persistent storage for orders, outbox messages, inbox records and order idempotency records.

Order creation and outbox persistence share a database transaction.

Multiple application replicas can access the same database. PostgreSQL locking and database constraints protect concurrent operations.

Database schema changes are managed through Entity Framework Core migrations.

---

## 5. Azure Service Bus

Azure Service Bus provides asynchronous message delivery.

The outbox publisher reads pending events from PostgreSQL and publishes them to Service Bus.

Incoming messages are processed by application background components. Durable inbox records support duplicate-message detection.

Publication failures and message-processing failures are handled separately. Outbox retry state is maintained in PostgreSQL, while Service Bus supports message redelivery and dead-lettering.

---

## 6. Kubernetes Deployment

The application is deployed to Azure Kubernetes Service using Helm.

The deployment configuration includes application replicas, resource requests and limits, health probes and container security settings.

Liveness and readiness probes use separate HTTP endpoints:

- `/health/live`
- `/health/ready`

Application containers run without root privileges. Azure Workload Identity is used for access to Azure resources.

The current demo environment is cost-optimized and does not provide production-level high availability.

---

## 7. Infrastructure Management

Azure infrastructure is provisioned through Terraform.

The supporting infrastructure includes:

| Resource                             | Responsibility           |
| ------------------------------------ | ------------------------ |
| Azure Kubernetes Service             | Application hosting      |
| Azure Database for PostgreSQL        | Transactional storage    |
| Azure Service Bus                    | Asynchronous messaging   |
| Azure Container Registry             | Container image storage  |
| Azure Key Vault                      | Secret management        |
| Microsoft Entra ID                   | Authentication           |
| Azure Monitor / Application Insights | Monitoring and telemetry |

Terraform configurations are maintained in `infra/`.

The Kubernetes deployment configuration is maintained in `deploy/helm/eurotrade/`.

---

## 8. Local Development

The application can be built and tested locally using the .NET SDK and Docker.

Docker Compose provides a local PostgreSQL instance. An in-memory event bus is available for development and testing without Azure Service Bus.

PostgreSQL integration tests use Testcontainers to exercise database behavior, including transaction rollback and concurrent message processing.

---

## 9. Planned Service Boundaries

Inventory reservation, payment processing and fulfillment are planned extensions to the current application.

Tenant management and product catalog capabilities may also evolve into separate application boundaries.

Independent deployment should be introduced when justified by scaling requirements, deployment independence, ownership or failure isolation.

The current implementation does not require separate microservices to demonstrate reliable order processing and asynchronous messaging.

---

## 10. Related Documentation

- [Architecture overview](overview.md)
- [Component architecture](component.md)
- [System context](context.md)
- [Network architecture](network.md)
- [Identity architecture](identity.md)
- [Architecture decisions](../adr/)
