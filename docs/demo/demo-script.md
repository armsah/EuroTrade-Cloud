# EuroTrade Cloud — Engineering Demo Script

## 1. Overview

**Target duration:** 7–9 minutes.

This walkthrough demonstrates the architecture, reliability mechanisms, security controls and operational validation of EuroTrade Cloud.

The focus is on engineering decisions and their implementation rather than a complete tour of the source code.

Before recording, open the repository README, architecture documentation, relevant source files, test results and GitHub Actions.

Avoid displaying credentials, access tokens, connection strings or other sensitive configuration.

---

## 2. Introduction — 45 Seconds

**Show:** Repository README.

EuroTrade Cloud is a multi-tenant B2B order-processing application built with .NET, PostgreSQL and Azure.

The project focuses on problems that are common in distributed systems: maintaining consistency between database transactions and message publication, handling duplicate delivery, enforcing tenant isolation and recovering from failures.

The current implementation provides an order-processing foundation with automated tests, cloud infrastructure definitions, observability and a versioned release pipeline.

Inventory, payment processing, fulfillment and saga orchestration are planned extensions.

---

## 3. Architecture — 60 Seconds

**Show:** `docs/architecture/overview.md` and the `src/` directory.

The solution follows Clean Architecture.

The Domain project contains business entities and rules. Application defines use cases and interfaces. Infrastructure implements PostgreSQL persistence and messaging. API exposes the HTTP endpoints.

Architecture tests enforce the dependency boundaries.

PostgreSQL provides transactional persistence, while Azure Service Bus handles asynchronous messaging.

The Azure environment uses AKS, with Terraform defining the infrastructure and Helm managing the Kubernetes deployment.

The current API and background workers run in the same deployment. Separate services may be introduced when operational requirements justify them.

---

## 4. Transactional Outbox — 75 Seconds

**Show:** `src/EuroTrade.Infrastructure/Messaging/OutboxPublisher.cs` and `src/EuroTrade.Infrastructure/Persistence/EfOrderWriter.cs`.

One important engineering problem is the dual-write failure scenario.

An order can be committed successfully to PostgreSQL while the subsequent attempt to publish an event fails.

EuroTrade Cloud addresses this using the transactional outbox pattern.

Order data, the idempotency record and the corresponding outbox event are committed in one database transaction.

A background publisher reads the stored event and sends it to Azure Service Bus.

If publication fails, the event remains in the database for retry, subject to the configured retry policy.

This avoids requiring a distributed transaction between the database and message broker.

---

## 5. Idempotency and Message Processing — 60 Seconds

**Show:** Inbox implementation and integration tests.

The system assumes at-least-once message delivery.

A publisher may send an event successfully and then fail before recording that publication in PostgreSQL. Retrying can therefore produce duplicate messages.

The durable inbox records processed message identifiers to detect repeated delivery.

Order creation also uses tenant-scoped idempotency keys, preventing repeated requests with the same key from creating additional orders.

PostgreSQL integration tests exercise transaction rollback, concurrent processing, idempotency and inbox deduplication.

The current Service Bus consumer records receipt of `OrderCreated` events. Future consumers that perform additional business operations must preserve these idempotency guarantees.

---

## 6. Tenant Isolation and Security — 60 Seconds

**Show:** `docs/architecture/tenant-isolation.md` and `src/EuroTrade.Api/Authorization/OrderAuthorization.cs`.

EuroTrade Cloud separates authentication, authorization and tenant ownership.

Microsoft Entra ID authenticates API callers.

Protected order endpoints require the appropriate `Orders.Read` or `Orders.Write` scope and a valid `tenant_id` claim.

The application derives tenant context from the authenticated identity. Order retrieval then filters by both tenant ID and order ID.

Automated tests verify that one tenant cannot retrieve another tenant's orders.

For Azure resource access, AKS uses Workload Identity and RBAC rather than embedding Azure client credentials in the application.

The shared PostgreSQL database currently relies on application-level tenant isolation. Database Row-Level Security remains a potential future defense-in-depth improvement.

---

## 7. Deployment and Observability — 60 Seconds

**Show:** `deploy/helm/eurotrade/` and the architecture documentation.

The application is packaged for Kubernetes using Helm.

Its security configuration includes non-root execution, a read-only root filesystem, disabled privilege escalation and dropped Linux capabilities.

Readiness and liveness probes support deployment health checks.

OpenTelemetry provides application tracing and metrics. Trace context is preserved through outbox publication to correlate asynchronous work with the originating request.

Relevant metrics include pending outbox messages, publication failures, duplicate inbox messages and processing duration.

Azure Monitor provides additional infrastructure and messaging telemetry.

The Azure environment is cost-optimized for demonstrations rather than designed for continuous production operation.

---

## 8. Performance and Recovery — 60 Seconds

**Show:** `docs/testing/slo.md` and the recorded performance evidence.

The project includes controlled performance and Kubernetes recovery testing.

The recorded four-minute load test issued 7,930 requests against `/health/ready`, using up to 25 virtual users.

The results showed zero HTTP failures, approximately 33 requests per second, p95 latency of 113.84 milliseconds and p99 latency of 163.55 milliseconds.

These results validate readiness-endpoint performance under the tested conditions. They do not establish order-processing throughput or maximum system capacity.

A separate recovery test intentionally deleted an API pod.

Kubernetes restored the deployment to two Ready replicas in 12.12 seconds, below the 120-second objective.

The tests provide measurable evidence for the demonstrated scenarios, not a production availability guarantee.

---

## 9. CI/CD and Release Engineering — 75 Seconds

**Show:** GitHub Actions and the `v1.0.2` GitHub Release.

GitHub Actions automates build, test and security validation.

The CI workflow restores dependencies, builds with warnings treated as errors, starts PostgreSQL, applies EF Core migrations and runs the automated test suite.

The security workflow performs CodeQL analysis and reviews dependency changes in pull requests.

Version tags trigger a separate release pipeline.

The validated `v1.0.2` release includes a published application archive, an SPDX Software Bill of Materials and SHA-256 checksums.

GitHub Actions also generates build provenance and SBOM attestations.

Earlier release attempts failed validation. Their tags were preserved, and the corrected release was published under a new version.

---

## 10. Closing — 30 Seconds

**Show:** Repository README.

EuroTrade Cloud demonstrates how application architecture, data consistency, asynchronous messaging, tenant security and cloud operations fit together.

The main engineering outcomes are reliable order persistence, explicit duplicate handling, tenant-scoped authorization, automated verification and traceable releases.

The implementation provides a foundation for extending the platform with inventory, payment and fulfillment workflows.

The repository contains the source code, infrastructure definitions, automated tests and supporting technical documentation.

---

## 11. Recording Checklist

Before publishing the walkthrough, confirm that:

- The architecture and important code paths are visible.
- The transactional outbox and durable inbox are explained.
- Tenant authorization and Workload Identity are demonstrated.
- Performance results are described within their actual test scope.
- The latest successful CI run and validated release are shown.
- No credentials or sensitive configuration are exposed.
- Text is readable and the audio is clear.

---

## 12. Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Component architecture](../architecture/component.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Testing strategy](../testing/strategy.md)
- [Service level objectives](../testing/slo.md)
- [Threat model](../threat-model/overview.md)
- [Release process](../release/release-process.md)
