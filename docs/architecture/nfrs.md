# EuroTrade Cloud — Non-Functional Requirements

## 1. Overview

This document defines the reliability, performance, security and operational requirements for EuroTrade Cloud.

The Azure demonstration environment is cost-optimized. Recorded test results establish an initial engineering baseline rather than production-level service guarantees.

---

## 2. Availability and Performance

The long-term availability objective is 99.9%. The current demonstration uses controlled test-window objectives defined in [Service Level Objectives](../testing/slo.md).

| Measurement              | Target        | Measured result |
| ------------------------ | ------------- | --------------- |
| Successful HTTP requests | >= 99%        | 100%            |
| API p95 latency          | < 500 ms      | 113.84 ms       |
| API p99 latency          | < 1,000 ms    | 163.55 ms       |
| Readiness p95 latency    | < 250 ms      | 113.84 ms       |
| Kubernetes recovery      | < 120 seconds | 12.12 seconds   |

The four-minute load test processed 7,930 requests with up to 25 virtual users, approximately 33 requests per second and no HTTP failures.

The measured p95 latency also satisfies the original architecture target of 400 ms.

Following intentional pod deletion, Kubernetes restored two Ready replicas without manual intervention.

These results apply to the tested workload and do not establish sustained production availability or maximum system capacity.

---

## 3. Security and Tenant Isolation

Microsoft Entra ID provides API authentication, while application authorization policies control access to tenant-scoped resources.

Azure Workload Identity and RBAC provide access to Azure resources without embedded Azure client secrets. Key Vault and Kubernetes Secrets support sensitive configuration management.

PostgreSQL and Key Vault use private connectivity. Application containers run with restricted privileges.

Tenant-scoped operations must establish an authorized tenant context before accessing business data. Credentials must not be committed to source control, included in container images or exposed through application logs.

Authorization and tenant-isolation behavior are covered by automated tests.

---

## 4. Transactional Consistency and Resilience

Order creation and outbox persistence must occur within the same PostgreSQL transaction.

The messaging architecture assumes at-least-once delivery and uses durable inbox records, idempotent processing, controlled retries and dead-lettering to handle failures and duplicate messages.

PostgreSQL row locking and database constraints protect concurrent operations.

Repeated order creation requests using the same tenant and idempotency key must not create additional orders.

Integration tests cover transaction rollback, concurrent outbox processing, order idempotency and inbox concurrency.

---

## 5. Deployment and Observability

Terraform defines the Azure infrastructure, while Helm manages Kubernetes deployment configuration.

The application uses configurable replicas, resource limits, health probes and container security settings.

OpenTelemetry provides application tracing and metrics. Trace context is preserved across the transactional outbox boundary.

Operational monitoring covers request latency, application health, outbox backlog, publication failures, duplicate messages and message-processing duration.

GitHub Actions provides automated build, testing and release controls. Releases must remain traceable to their source revision and generated artifacts.

---

## 6. Maintainability and Testability

The application follows Clean Architecture, keeping domain logic independent of infrastructure and external integrations.

Architecture tests enforce project dependency boundaries. Unit, integration and end-to-end tests validate application behavior.

PostgreSQL integration tests use Testcontainers to exercise real database transactions and concurrency behavior.

Architectural decisions, infrastructure configuration and deployment definitions are maintained in version control.

---

## 7. Scalability, Cost and Limitations

Scaling decisions should be based on measured request volume, database capacity, messaging throughput and infrastructure cost.

The API and background workers currently share the same deployable application. Independent service deployment should be introduced when operational requirements justify it.

The demonstration infrastructure can be provisioned and removed when required to control recurring Azure costs.

Further development includes:

- Inventory reservation, payment simulation and fulfillment.
- Persistent saga orchestration and compensating operations.
- Business audit records and document storage.
- Production-level availability and disaster recovery.
- Extended capacity testing, alerting and operational SLO validation.

These capabilities are planned rather than established features of the current implementation.

---

## 8. Related Documentation

- [Architecture overview](overview.md)
- [Identity architecture](identity.md)
- [Network architecture](network.md)
- [Tenant isolation](tenant-isolation.md)
- [Service level objectives](../testing/slo.md)
- [Testing strategy](../testing/strategy.md)
- [Operational runbooks](../runbooks/overview.md)
- [Release process](../release/release-process.md)
- [Infrastructure costs](../cost/overview.md)
