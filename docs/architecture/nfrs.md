# EuroTrade Cloud — Non-Functional Requirements

## 1. Purpose

This document defines the non-functional requirements for EuroTrade Cloud and records the evidence available for evaluating them.

The requirements cover reliability, performance, security, tenant isolation, deployment, observability, maintainability and cost.

EuroTrade Cloud is a production-oriented portfolio application. Its Azure demonstration environment is cost-optimized and should not be treated as a continuously operated, highly available production service.

Requirements are distinguished from measured results and planned improvements.

---

## 2. Availability and Recovery

The architecture should support reliable service operation and recovery from common application failures.

The original design objective is 99.9% availability. This is a target for future operational maturity, not an availability level established by the current demonstration.

The controlled test-window objective defined in [Service Level Objectives](../testing/slo.md) is at least 99% successful HTTP requests.

The application provides separate health endpoints:

- `/health/live` checks application liveness.
- `/health/ready` checks readiness, including database connectivity.

Kubernetes uses these endpoints to determine application health.

### Recorded Evidence

During the P10 validation:

| Measurement              | Target            | Result        |
| ------------------------ | ----------------- | ------------- |
| Successful HTTP requests | At least 99%      | 100%          |
| Kubernetes pod recovery  | Below 120 seconds | 12.12 seconds |
| Replicas after recovery  | 2 Ready           | 2 Ready       |
| Readiness after recovery | HTTP 200          | HTTP 200      |

The recovery test involved intentionally deleting a running API pod and measuring the time required to restore two Ready replicas.

These results demonstrate behavior during a controlled test window. They do not establish monthly availability or disaster recovery capability.

Evidence: [P10 Performance and Recovery](../../results/p10/README.md).

---

## 3. Performance

The application should maintain predictable response times under a documented workload.

The original architecture target specified p95 API latency below 400 ms. The P10 test-window SLO defines:

- API p95 latency below 500 ms.
- API p99 latency below 1,000 ms.
- Health endpoint p95 latency below 250 ms.

These thresholds apply to the tested workload rather than every possible API operation.

### Recorded Load-Test Results

| Measurement           | Result                |
| --------------------- | --------------------- |
| Requests              | 7,930                 |
| Maximum virtual users | 25                    |
| Test duration         | 4 minutes             |
| Throughput            | 32.97 requests/second |
| Average latency       | 74.32 ms              |
| p95 latency           | 113.84 ms             |
| p99 latency           | 163.55 ms             |
| Maximum latency       | 376.67 ms             |
| HTTP failure rate     | 0%                    |

The recorded p95 result satisfies both the original 400 ms design target and the 500 ms test-window SLO.

Further capacity testing is required before making claims about sustained throughput, larger workloads or production scalability.

Evidence: [P10 Performance and Recovery](../../results/p10/README.md).

---

## 4. Security and Identity

The platform must protect application endpoints, Azure resources and tenant-scoped data.

The current security architecture uses:

- Microsoft Entra ID for API authentication.
- Separate authorization policies for order read and write operations.
- Tenant-aware authorization before accessing tenant-scoped resources.
- Azure Workload Identity for authentication from AKS to Azure resources.
- Azure RBAC for resource permissions.
- Azure Key Vault for secret management.
- Kubernetes Secrets for database connection-string configuration.
- Container security restrictions, including non-root execution and disabled privilege escalation.

Application workloads must not require embedded Azure client secrets.

Sensitive credentials must not be committed to source control or included in container images.

Database credentials remain a separate concern because the current PostgreSQL integration uses a connection string.

### Verification

Security-related evidence includes authorization tests, tenant-isolation tests, the identity architecture and GitHub Actions security controls.

See [Identity Architecture](identity.md) and [Threat Model](../threat-model/overview.md).

---

## 5. Tenant Isolation

Every tenant-scoped operation must establish an authorized tenant context before accessing business data.

Authentication alone does not grant permission to access another tenant's resources.

The application must reject unauthorized cross-tenant access even when a caller knows another tenant's resource identifier.

The current order API applies tenant authorization and uses tenant-scoped repository operations.

Automated tests cover authorization and tenant-isolation behavior.

See [Tenant Isolation](tenant-isolation.md).

---

## 6. Transactional Consistency

An order and its corresponding publication intent must be persisted atomically.

The application uses a transactional outbox to commit the order and its outbox event within the same PostgreSQL transaction.

```text
Order creation
      |
      v
PostgreSQL transaction
      |
      +-- Order record
      |
      +-- Outbox event
      |
      v
    Commit
```

A background publisher sends pending outbox events after the transaction commits.

This design prevents the application from committing an order without recording the intent to publish its event. It does not make the PostgreSQL transaction and Service Bus publication atomic.

Duplicate publication remains possible and must be handled through idempotent processing.

Integration tests cover transaction rollback and concurrent outbox processing.

---

## 7. Messaging Reliability

The messaging design assumes at-least-once delivery.

The system must tolerate duplicate delivery, transient publication failures and application restarts without repeating completed business operations.

The current implementation provides:

- Transactional outbox persistence.
- Background publication to Azure Service Bus.
- Publication retries.
- Durable inbox records for duplicate-message detection.
- Message-processing failure handling.
- Dead-lettering support.
- Trace context propagation across asynchronous boundaries.

PostgreSQL row locking through `FOR UPDATE SKIP LOCKED` supports concurrent outbox publishers.

Broker-level duplicate detection, where available, is supplementary and does not replace consumer-side idempotency.

Ordering guarantees must be evaluated for each workflow rather than assumed across all messages.

---

## 8. API Reliability

The HTTP API must validate incoming requests and enforce authentication and authorization.

Order creation requires an `Idempotency-Key` header.

The API returns appropriate status codes for invalid requests, conflicting idempotency requests and unavailable orders.

Repeated requests using the same tenant and idempotency key must not create additional orders.

The current API exposes order creation and retrieval endpoints. Additional order lifecycle operations are planned.

---

## 9. Deployment and Infrastructure

The application is packaged as a container and deployed to Azure Kubernetes Service through Helm.

Infrastructure is defined through Terraform.

The deployment architecture includes:

- Kubernetes health probes.
- Configurable application replicas.
- Resource requests and limits.
- Container security settings.
- Azure Container Registry for images.
- Azure Workload Identity.
- GitHub Actions workflows for build and release automation.

Deployment configuration and infrastructure definitions must remain version controlled.

The demo environment supports controlled deployment and recovery testing. More extensive availability, rollback and disaster recovery validation would be required for continuous production operation.

See [Container Architecture](container.md) and [Release Process](../release/release-process.md).

---

## 10. Observability

The application must provide enough telemetry to investigate request failures, database issues and asynchronous message-processing problems.

OpenTelemetry provides application tracing and metrics.

Trace context is retained in outbox records and restored during message publication to preserve correlation across the asynchronous boundary.

Application metrics include:

| Metric                           | Purpose                     |
| -------------------------------- | --------------------------- |
| `orders_created_total`           | Successfully created orders |
| `outbox_pending_messages`        | Unpublished outbox records  |
| `outbox_publish_failures_total`  | Failed publication attempts |
| `message_processing_duration`    | Message processing duration |
| `inbox_duplicate_messages_total` | Duplicate messages detected |
| `dead_lettered_messages_total`   | Dead-lettered messages      |

Azure Monitor provides additional infrastructure and messaging telemetry.

The P10 evidence includes monitoring output from the controlled Azure test environment.

Further work is needed to define and validate alert thresholds, error budgets and operational escalation procedures.

---

## 11. Data Protection

PostgreSQL stores transactional business data.

The application must protect credentials and tenant information in storage, configuration and logs.

Security requirements include encrypted communication, restricted resource access, tenant-aware authorization and avoidance of sensitive data in logs.

Azure Key Vault supports secret management. The current deployment supplies the PostgreSQL connection string through a Kubernetes Secret.

Document storage through Azure Blob Storage is a potential future capability, not a completed component of the current order-processing implementation.

---

## 12. Maintainability and Testability

The codebase uses four projects to separate responsibilities:

- Domain
- Application
- Infrastructure
- API

Business logic should remain independent of Azure infrastructure, persistence technology and HTTP request handling.

Architecture tests enforce project dependency boundaries.

The automated test suite covers domain rules, application behavior, architecture constraints, authorization, tenant isolation, concurrency and message-processing behavior.

PostgreSQL integration tests use Testcontainers to exercise database behavior against a real PostgreSQL instance.

Significant architectural decisions are documented through ADRs.

The test strategy should evolve alongside the implementation rather than require unsupported test categories to be described as complete.

---

## 13. Scalability

The application should support increasing workload through measured changes to application resources, database capacity and messaging throughput.

The current deployment packages the API and background processing components together.

Application replicas can be configured independently of the underlying Azure infrastructure, but the API and hosted workers are not currently separate deployable services.

Scaling decisions must account for:

- API request volume.
- PostgreSQL connection and transaction capacity.
- Outbox backlog.
- Message publication and processing throughput.
- Database locking behavior.
- Infrastructure cost.

Independent deployment of additional services should be introduced only when workload characteristics or operational requirements justify the complexity.

The recorded P10 load test provides an initial performance baseline, not a complete capacity model.

---

## 14. Cost and Infrastructure Reproducibility

The Azure environment is intended for demonstration and validation rather than continuous production operation.

Terraform manages infrastructure definitions so the environment can be provisioned and removed when required.

Cost estimates must distinguish the demonstration configuration from a highly available production deployment.

Key cost drivers include AKS compute, PostgreSQL, Service Bus, networking, registry storage and monitoring.

See [Infrastructure Cost Overview](../cost/overview.md).

---

## 15. Release and Security Controls

Releases should be traceable to their source commit and build artifacts.

The project includes GitHub Actions workflows for continuous integration and release automation.

Release evidence should establish:

- Successful build and automated tests.
- Applicable dependency and code security checks.
- Application version and source revision.
- Generated release artifacts.
- Software Bill of Materials where produced.
- Artifact integrity information.

Security findings must be assessed and remediated before release when they exceed the project's accepted risk level.

See [Release Process](../release/release-process.md).

---

## 16. Planned Requirements

The following capabilities are outside the current completed order-processing scope:

| Capability           | Planned requirement                                            |
| -------------------- | -------------------------------------------------------------- |
| Inventory            | Reserve and release stock                                      |
| Payment simulation   | Model payment success and failure                              |
| Fulfillment          | Coordinate shipment processing                                 |
| Saga orchestration   | Persist workflow state and execute compensating operations     |
| Business audit trail | Record tenant-scoped business actions                          |
| Notifications        | Deliver customer-facing events through a notification provider |
| Document storage     | Store and authorize access to business documents               |

When these capabilities are implemented, their reliability, authorization, testability and operational requirements will be defined in greater detail.

Compensating operations must be idempotent and safe to retry. They should not be described as implemented until the corresponding workflows exist and have been tested.

---

## 17. Verification Summary

| Area                      | Requirement or target                        | Current evidence                                        |
| ------------------------- | -------------------------------------------- | ------------------------------------------------------- |
| Availability              | 99% successful requests during test window   | 100% recorded in P10                                    |
| Design availability       | 99.9% operational objective                  | Not established by short-duration testing               |
| API latency               | p95 below 500 ms                             | 113.84 ms recorded in P10                               |
| API latency               | p99 below 1,000 ms                           | 163.55 ms recorded in P10                               |
| Kubernetes recovery       | Below 120 seconds                            | 12.12 seconds recorded in P10                           |
| Tenant isolation          | Prevent unauthorized cross-tenant access     | Authorization and tenant-isolation tests                |
| Transactional consistency | Persist orders and outbox events atomically  | PostgreSQL integration tests                            |
| Messaging                 | Handle retries and duplicate delivery        | Outbox, inbox and concurrency tests                     |
| Identity                  | Entra ID and Azure Workload Identity         | Identity configuration and recorded AKS verification    |
| Observability             | Traces and application metrics               | OpenTelemetry configuration and P10 monitoring evidence |
| Deployment                | Reproducible configuration                   | Terraform, Helm and GitHub Actions                      |
| Saga compensation         | Recover failed multi-step business workflows | Planned                                                 |
| Business audit trail      | Record and query business audit events       | Planned                                                 |

Results represent the documented implementation and recorded validation work. They must not be interpreted as guarantees for an environment that is no longer running or has not been continuously monitored.

---

## 18. Related Documentation

- [Architecture Overview](overview.md)
- [Component Architecture](component.md)
- [Container Architecture](container.md)
- [Identity Architecture](identity.md)
- [Tenant Isolation](tenant-isolation.md)
- [Service Level Objectives](../testing/slo.md)
- [Testing Strategy](../testing/strategy.md)
- [Performance and Recovery Evidence](../../results/p10/README.md)
- [Release Process](../release/release-process.md)
- [Operational Runbooks](../runbooks/overview.md)
