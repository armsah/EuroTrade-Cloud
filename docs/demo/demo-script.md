# EuroTrade Cloud — 8–10 Minute Demo Script

## Purpose

This demo presents EuroTrade Cloud as a production-oriented engineering portfolio project.

The objective is not to walk through every source file. The objective is to demonstrate the architectural decisions, reliability mechanisms, security boundaries, operational evidence and release engineering behind the system.

**Target duration:** approximately 9 minutes.

---

# Before Recording

Prepare these browser/editor tabs before starting:

1. GitHub repository root / README
2. `docs/architecture/overview.md`
3. relevant Outbox implementation
4. relevant Inbox/idempotency implementation
5. `docs/architecture/tenant-isolation.md`
6. `deploy/helm/eurotrade/`
7. `docs/threat-model/overview.md`
8. `results/p10/README.md`
9. `results/p10/monitoring/azure-monitor-p10.png`
10. GitHub Actions page
11. successful `v1.0.2` Release workflow
12. GitHub Release `v1.0.2`

Keep the browser zoom and editor font large enough to remain readable in a 1080p recording.

Do not expose credentials, connection strings containing real passwords, tokens, subscription identifiers, or other secrets during the recording.

---

# 0:00–0:45 — Introduction

## Screen

Show the top of the repository README.

## Narration

Hi, this is EuroTrade Cloud.

It is a production-oriented multi-tenant B2B order-processing platform that I built with .NET, PostgreSQL and Azure.

The purpose of the project is not simply to demonstrate a CRUD API. I wanted to address engineering problems that appear in distributed enterprise applications: transactional consistency, asynchronous messaging, duplicate delivery, tenant isolation, cloud identity, observability, failure recovery, infrastructure automation and secure software releases.

The project also includes measurable validation. The load test processed 7,930 requests with zero request failures and a p95 latency of approximately 114 milliseconds, and Kubernetes pod recovery was measured at just over 12 seconds.

---

# 0:45–1:35 — Architecture

## Screen

Open the architecture documentation and briefly show the repository structure.

Show:

```text
Domain
   ↓
Application
   ↓
Infrastructure
   ↓
API
```

## Narration

The application follows Clean Architecture.

The Domain project contains the core business model. Application contains use cases and abstractions. Infrastructure implements persistence, messaging and other external integrations, while the API is the delivery layer.

I also use architecture tests to enforce dependency boundaries automatically, so the architecture is not dependent only on developer convention.

At the platform level, PostgreSQL provides transactional persistence, Azure Service Bus handles asynchronous messaging, AKS is the deployment target, and Terraform and Helm define the infrastructure and Kubernetes deployment.

Important technology decisions are documented as ADRs, including the choice of AKS, Service Bus, PostgreSQL and the tenant-isolation strategy.

---

# 1:35–2:50 — Transactional Outbox

## Screen

Show the Outbox implementation and, if useful, the reliable-messaging section of the README.

## Narration

One of the main engineering problems in the project is the database-and-message-broker dual-write problem.

Imagine that an order is successfully committed to PostgreSQL, but publishing its event to Service Bus fails immediately afterward.

If those are independent operations, the database says the order exists but downstream systems may never receive the event.

EuroTrade Cloud addresses this using the Transactional Outbox pattern.

The order and the Outbox event are persisted in the same PostgreSQL transaction.

Once that transaction commits, a background publisher reads the durable Outbox record and publishes it to Azure Service Bus.

If Service Bus is temporarily unavailable, the publication can be retried because the intent to publish has already been persisted.

This means a temporary broker failure does not cause the business event to disappear.

---

# 2:50–3:45 — At-Least-Once Delivery and Idempotency

## Screen

Show the Inbox/idempotency implementation or associated tests.

## Narration

The other side of reliable messaging is duplicate delivery.

The system deliberately assumes at-least-once delivery rather than pretending that distributed processing is exactly once.

For example, an event can be published successfully and then the application can crash before the Outbox record is marked as published. After restart, that event may be published again.

Consumers therefore need to tolerate duplicates.

EuroTrade Cloud uses durable Inbox state and idempotency mechanisms so that receiving the same message more than once does not execute the same business operation more than once.

The project also tests concurrency, retries, rollback behavior, duplicate processing and failure paths against PostgreSQL rather than relying exclusively on mocks.

---

# 3:45–4:40 — Multi-Tenancy and Security

## Screen

Show:

- `docs/architecture/tenant-isolation.md`
- identity documentation
- relevant authorization code if convenient

## Narration

Another important boundary is multi-tenancy.

I treat authentication, authorization and tenant ownership as separate concerns.

Authentication establishes who the caller is. Authorization establishes what that identity is allowed to do. Tenant authorization then establishes whether that caller may access the requested tenant's resource.

Tenant ownership comes from trusted application identity context rather than simply trusting a tenant identifier supplied by the request.

For Azure access, the application uses Microsoft Entra ID, RBAC and AKS Workload Identity.

That means the workload can authenticate to Azure services without embedding long-lived Azure credentials in the application.

---

# 4:40–5:25 — Kubernetes and Runtime Hardening

## Screen

Show the Helm chart, particularly the Deployment/security-context configuration.

## Narration

The workload is packaged with Helm and deployed to Kubernetes.

The container runs as a non-root user, and the Kubernetes security context applies controls including `runAsNonRoot`, disabled privilege escalation, a read-only root filesystem, dropped Linux capabilities and the default seccomp profile.

The Azure reference infrastructure itself is defined using Terraform.

The goal is to keep application, infrastructure and deployment configuration reproducible and reviewable in source control.

The portfolio Azure environment was deliberately cost-controlled rather than presented as a permanently running, fully highly available production environment.

---

# 5:25–6:15 — Observability

## Screen

Show the observability section of the README and then the Azure Monitor screenshot:

```text
results/p10/monitoring/azure-monitor-p10.png
```

## Narration

For observability, the application uses OpenTelemetry.

An important detail is that trace context is preserved through the Outbox so that an HTTP request can be correlated with asynchronous publication that occurs later.

The application also exposes business and messaging reliability metrics.

Examples include orders created, pending Outbox messages, publication failures, duplicate Inbox messages, message-processing duration and dead-lettered messages.

Azure Monitor and Service Bus complement these application metrics with infrastructure telemetry such as queue depth, dead-letter queue depth, broker errors and throttling.

---

# 6:15–7:20 — Performance, SLOs and Recovery

## Screen

Open:

```text
results/p10/README.md
```

Show the smoke, load and recovery results.

## Narration

I wanted the reliability claims in the project to be measurable rather than purely architectural.

For the smoke test, all 28 checks passed, there were zero request failures, and p95 latency was about 84 milliseconds.

For the load test, the application processed 7,930 requests, reaching 25 virtual users and approximately 33 requests per second.

All checks passed, request failures remained at zero percent, p95 latency was approximately 114 milliseconds and p99 was approximately 164 milliseconds.

I also performed a recovery test by deliberately deleting a running application pod.

Kubernetes restored the deployment in 12.12 seconds, well inside the defined recovery objective of 120 seconds.

After recovery, both replicas were Ready and the internal readiness endpoint returned HTTP 200 Healthy.

The raw test output and monitoring evidence are committed under `results/p10`.

---

# 7:20–8:25 — CI/CD and Security

## Screen

Open GitHub Actions.

Show the green CI and Security workflows.

## Narration

The project also treats CI and software supply-chain security as part of the architecture.

The CI workflow restores dependencies, builds in Release configuration with warnings treated as errors, starts an ephemeral PostgreSQL instance, applies EF Core migrations and executes the automated test suite.

Test results are retained as workflow artifacts.

A separate security workflow runs CodeQL analysis for C#.

Dependency review is also configured for pull requests so newly introduced vulnerable dependencies can fail validation according to the configured severity policy.

The workflows use explicit GitHub token permissions rather than relying on unnecessarily broad defaults.

---

# 8:25–9:15 — SBOM, Attestations and Release

## Screen

Show the successful `v1.0.2` Release workflow.

Then show the `v1.0.2` GitHub Release and its assets.

## Narration

Tagged versions trigger a dedicated release pipeline.

The successfully validated release is `v1.0.2`.

The release pipeline rebuilds and tests the application, validates the database migrations, publishes the API and creates a versioned release archive.

It then generates an SPDX JSON Software Bill of Materials and SHA-256 checksums.

GitHub Actions also creates build provenance and SBOM attestations, providing additional evidence about how the release artifact was produced and which SBOM belongs to it.

The final GitHub Release contains the application archive, the SPDX SBOM and the checksum file.

Release tags are treated as immutable.

During development, `v1.0.0` and `v1.0.1` exposed release-pipeline problems. Instead of rewriting those tags, I corrected the workflow on `main` and created `v1.0.2`.

That preserves the release history rather than hiding failed release attempts.

---

# 9:15–9:50 — Closing

## Screen

Return to the top of the README or the Engineering Takeaways section.

## Narration

The main objective of EuroTrade Cloud is to demonstrate engineering judgment across application architecture and cloud operations.

The important ideas are transactional consistency with the Outbox pattern, idempotent handling of at-least-once messaging, explicit tenant security boundaries, workload identity instead of embedded credentials, observable asynchronous processing, measurable reliability objectives, infrastructure as code, and verifiable releases.

The current implementation deliberately focuses on the order-processing platform foundation. Inventory, payment, fulfillment and Saga orchestration are documented as future capabilities rather than represented as completed functionality.

All architecture documentation, tests, infrastructure definitions, performance evidence and release evidence are available in this repository.

Thanks for watching.

---

# Recording Checklist

Before publishing the video, verify:

- duration is between 8 and 10 minutes
- repository name is visible early
- architecture is explained before detailed code
- Transactional Outbox is clearly explained
- duplicate delivery/idempotency is explained
- tenant isolation is mentioned
- Workload Identity is mentioned
- Kubernetes hardening is shown
- observability is shown
- actual P10 measurements are shown
- green CI workflow is shown
- green Security workflow is shown
- green `v1.0.2` Release workflow is shown
- SBOM is visible
- SHA256SUMS is visible
- no secrets or credentials appear
- no Azure portal identifiers needlessly appear
- text is readable at normal video resolution
- microphone audio is clear
- unnecessary pauses are removed

---

# Recommended Video Title

```text
EuroTrade Cloud — .NET/Azure Production Architecture Demo | AKS, Service Bus, Terraform, Outbox
```

# Suggested Video Description

EuroTrade Cloud is a production-oriented multi-tenant B2B order-processing reference architecture built with .NET, PostgreSQL and Azure.

This engineering walkthrough covers Clean Architecture, the Transactional Outbox pattern, durable Inbox/idempotency, Azure Service Bus, tenant-aware authorization, Microsoft Entra ID, AKS Workload Identity, Terraform, Helm, Kubernetes security hardening, OpenTelemetry, performance/recovery testing, GitHub Actions, CodeQL, SPDX SBOM generation and artifact attestations.

Repository:

https://github.com/armsah/EuroTrade-Cloud

Validated release: v1.0.2
