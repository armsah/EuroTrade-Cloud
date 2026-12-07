# EuroTrade Cloud — Service Level Objectives

## 1. Overview

EuroTrade Cloud defines measurable objectives for HTTP availability, latency, Kubernetes recovery and messaging reliability.

These objectives apply to controlled validation of the demonstration environment. They are not production service-level guarantees.

---

## 2. Availability and Performance

| Indicator | Objective | Recorded result | Status |
| --- | --- | --- | --- |
| Successful HTTP requests | ≥ 99% | 100% | Pass |
| HTTP p95 latency | < 500 ms | 113.84 ms | Pass |
| HTTP p99 latency | < 1,000 ms | 163.55 ms | Pass |
| Readiness p95 latency | < 250 ms | 113.84 ms | Pass |
| Kubernetes pod recovery | < 120 seconds | 12.12 seconds | Pass |

Availability is calculated as successful HTTP requests divided by total HTTP requests during the measurement window.

The performance test used Grafana k6 against `/health/ready`, which checks application readiness and PostgreSQL connectivity.

The four-minute load test completed 7,930 requests with a maximum of 25 virtual users, approximately 33 requests per second and no HTTP failures.

These measurements do not establish order-processing throughput, maximum capacity or sustained production availability.

---

## 3. Kubernetes Recovery

Recovery time is measured from intentional deletion of an API pod until the deployment reports two Ready replicas.

The recorded recovery time was **12.12 seconds**, against an objective of less than 120 seconds.

After recovery, both replicas were Ready and `/health/ready` returned HTTP 200.

This test validates recovery from one controlled pod deletion. It does not establish recovery times for database outages, node failures or regional disasters.

---

## 4. Messaging Reliability

**Indicator:** Successfully committed order events that are eventually published and processed.

**Objective:** No loss of committed order events during controlled failure testing.

The implementation uses a transactional outbox, at-least-once delivery, retries and a durable inbox to support reliable processing.

Messaging reliability requires separate verification through database records, publisher logs, broker telemetry and inbox processing results.

The recorded HTTP load and pod-recovery results do not independently establish that the messaging objective was met.

---

## 5. Monitoring and Validation

Relevant application metrics include:

- `outbox_pending_messages`
- `outbox_publish_failures_total`
- `inbox_duplicate_messages_total`
- `dead_lettered_messages_total`
- `message_processing_duration`

Future validation should include sustained application workloads, broker failure scenarios, resource saturation and recovery from infrastructure outages.

SLO thresholds should be reviewed against representative production traffic before they are used for operational commitments.

---

## 6. Related Documentation

- [Testing strategy](strategy.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Operational runbooks](../runbooks/overview.md)
- [Architecture overview](../architecture/overview.md)