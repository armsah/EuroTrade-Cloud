# ADR-0002: Choose Azure Service Bus over Azure Event Hubs

## Status

Accepted

## Date

2026-08-16

## Context

EuroTrade Cloud requires reliable asynchronous messaging for order processing and future fulfillment workflows.

Business messages require durable delivery, explicit settlement, retry handling, dead-lettering and duplicate protection.

Azure Service Bus and Azure Event Hubs were considered.

## Decision

Use Azure Service Bus as the primary messaging platform for business commands and events.

The application uses a messaging abstraction to keep business logic independent of the underlying transport.

## Alternatives Considered

### Azure Event Hubs

Event Hubs is designed for high-throughput event streaming, telemetry ingestion and analytics.

Its partition-based consumption model is less suitable for business workflows requiring individual message settlement and dead-letter handling.

### Azure Service Bus

Service Bus provides queues, topics, subscriptions, message settlement, dead-letter queues and duplicate detection.

It also supports sessions for workflows requiring ordered message processing.

These capabilities align with the reliability requirements of asynchronous business operations.

## Rationale

Service Bus was selected because EuroTrade Cloud prioritizes reliable business-message processing over high-volume event streaming.

The transactional outbox ensures that order creation and message publication intent are committed within the same PostgreSQL transaction.

The outbox publisher delivers events to the broker after the transaction commits. Durable inbox records support duplicate-message detection during consumption.

The architecture assumes at-least-once delivery. Broker-level duplicate detection does not replace application-level idempotency.

Tenant ownership and trace context must be preserved during asynchronous processing.

## Consequences

Service Bus introduces additional infrastructure, configuration and operational responsibilities.

Consumers must tolerate duplicate delivery, transient failures and application restarts. Failed messages require appropriate retry policies, dead-letter handling and operational monitoring.

Global message ordering is not assumed. Service Bus sessions may be introduced where individual workflows require ordered processing.

The current implementation supports order-event publication and consumption. Inventory reservation, payment simulation, fulfillment and saga orchestration remain planned capabilities.

Event Hubs may be considered separately if future streaming or analytics requirements justify its introduction.

## Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Component architecture](../architecture/component.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Operational runbooks](../runbooks/overview.md)
- [ADR-0003: PostgreSQL database](0003-postgresql-database.md)
