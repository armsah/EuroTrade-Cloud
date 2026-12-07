# EuroTrade Cloud — Operational Runbooks

## 1. Overview

This document provides operational procedures for diagnosing and recovering the EuroTrade Cloud demonstration environment.

The application runs on Azure Kubernetes Service (AKS), uses PostgreSQL for transactional data and Azure Service Bus for asynchronous messaging.

Operational changes should be based on observed failures, with verification after remediation. Production recovery, disaster recovery and automated alerting require additional validation.

---

## 2. Application Health and Kubernetes

The API exposes two health endpoints:

| Endpoint | Purpose |
| --- | --- |
| `/health/live` | Confirms that the application process is running |
| `/health/ready` | Checks application readiness, including PostgreSQL connectivity |

The Helm chart configures two replicas, rolling updates, resource limits and a Pod Disruption Budget.

Inspect the deployment using the correct Kubernetes context and namespace:

```bash
kubectl config current-context
kubectl get deployments,pods -n <namespace>
kubectl describe deployment <deployment> -n <namespace>
kubectl get events -n <namespace> --sort-by=.lastTimestamp
```

For application errors or failed readiness checks:

```bash
kubectl logs deployment/<deployment> -n <namespace> --tail=100
kubectl rollout status deployment/<deployment> -n <namespace>
```

Investigate container restarts, image pull failures, insufficient resources, configuration errors and database connectivity before restarting workloads.

If a recent deployment caused the incident, inspect its rollout history:

```bash
kubectl rollout history deployment/<deployment> -n <namespace>
```

Rollback should use a previously validated application version. Confirm the selected revision and its configuration before changing the deployment.

---

## 3. PostgreSQL Connectivity

PostgreSQL connectivity is part of the API readiness check.

If `/health/live` succeeds but `/health/ready` fails:

1. Check application logs for connection or authentication errors.
2. Verify that the PostgreSQL server is available.
3. Check private endpoint connectivity and DNS resolution.
4. Verify that the application has the required database configuration and credentials.
5. Check connection limits and database resource utilization.

The Azure environment uses private connectivity to PostgreSQL. Network access, authentication and service availability should be investigated separately.

Do not modify database records, reset credentials or change firewall rules without identifying the cause.

After remediation, confirm that readiness succeeds and affected API operations behave normally.

---

## 4. Transactional Outbox

Order creation writes the order and its outbox event within the same database transaction.

A background publisher sends pending events to the configured event bus. PostgreSQL row locking allows multiple replicas to claim different message batches.

Monitor:

| Signal | Interpretation |
| --- | --- |
| `outbox_pending_messages` | Unpublished messages that have not permanently failed |
| `outbox_publish_failures_total` | Failed publication attempts |
| Publisher error logs | Broker, serialization or database failures |
| Critical poison-message logs | Messages that cannot be published automatically |

The publisher processes batches of up to 20 messages, retries transient failures with backoff and stops retrying after the configured attempt limit.

When the backlog increases:

1. Confirm application and PostgreSQL availability.
2. Check publisher logs and recent deployment changes.
3. Verify Azure Service Bus connectivity and permissions.
4. Inspect the failed message type and error without exposing sensitive payload data.
5. Confirm whether the backlog decreases after the underlying issue is resolved.

Permanently failed outbox messages are excluded from `outbox_pending_messages`. Investigate critical logs and database failure records separately.

Do not manually change publication status or replay messages without checking whether the broker already accepted the event. Delivery is at least once, so duplicate publication is possible.

---

## 5. Azure Service Bus and Dead-Letter Messages

The Azure deployment uses a Service Bus queue for order events.

The consumer explicitly completes successfully processed messages. Invalid or unsupported event payloads are dead-lettered, while processing exceptions cause messages to be abandoned for retry.

Investigate messaging incidents using Azure Monitor, Service Bus queue metrics and application logs.

| Symptom | Initial investigation |
| --- | --- |
| Queue depth increases | Consumer availability, throughput and processing errors |
| Dead-letter count increases | Dead-letter reason, message type and payload compatibility |
| Repeated deliveries | Consumer exceptions, lock expiration and settlement failures |
| Duplicate messages | Inbox deduplication results and original message identifiers |

Relevant application metrics include:

- `message_processing_duration`
- `inbox_duplicate_messages_total`
- `dead_lettered_messages_total`

The inbox records processed message identifiers to support idempotent consumption.

Before replaying a dead-lettered message, identify and correct the original failure. Verify the event type, tenant context and expected processing outcome.

Replaying messages can trigger duplicate delivery. Do not clear the dead-letter queue or resubmit messages in bulk without an approved recovery procedure.

---

## 6. Deployment and Recovery

Application releases are validated through GitHub Actions. Azure deployment configuration is maintained through Terraform and Helm.

For a failed deployment:

1. Review the corresponding GitHub Actions workflow.
2. Check the deployed image version and Helm configuration.
3. Inspect Kubernetes events and application logs.
4. Verify readiness and database connectivity.
5. Restore the previous validated application version if necessary.

Infrastructure changes should be reviewed through Terraform plans before application. Avoid manual Azure changes that would create configuration drift.

Database restoration and destructive schema changes require separate recovery procedures. Kubernetes deployment rollback does not automatically reverse database migrations.

A controlled pod-deletion test previously restored two Ready replicas in approximately 12 seconds. This demonstrates recovery under the tested conditions, not guaranteed availability during broader infrastructure failures.

---

## 7. Security and Incident Handling

Authentication uses Microsoft Entra ID, and order access is restricted through authorization policies and tenant-scoped database operations.

Suspected credential exposure, unauthorized access or cross-tenant data access requires immediate investigation and escalation.

Preserve relevant logs, deployment history, request identifiers and security events without recording secrets or access tokens.

Privileged actions should use individual identities and least-privilege permissions. Credential rotation, permission changes and resource isolation must follow an approved incident response procedure.

For significant incidents, record the affected environment, customer or tenant impact, detection time, actions taken and recovery verification.

---

## 8. Operational Verification

An incident should be closed only after the affected behavior has been verified.

Depending on the failure, confirm:

- Kubernetes workloads are Ready.
- `/health/live` and `/health/ready` respond successfully.
- Relevant API operations complete without unexpected errors.
- PostgreSQL connectivity is restored.
- Outbox backlog and publication failures are stable.
- Service Bus queue and dead-letter counts are understood.
- Application traces and logs show no continuing failures.

Document the cause, corrective action and any required monitoring or runbook improvements.

---

## 9. Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Network architecture](../architecture/network.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Release process](../release/release-process.md)
- [Service level objectives](../testing/slo.md)
- [Threat model](../threat-model/overview.md)