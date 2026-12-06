# EuroTrade Cloud — System Context

## 1. Purpose

This document describes EuroTrade Cloud from a C4 System Context perspective. It identifies the system boundary, its users and its external dependencies.

---

## 2. System Overview

EuroTrade Cloud is a multi-tenant B2B order-processing application designed for European business customers.

The current implementation supports order creation, order retrieval, tenant-aware authorization, transactional persistence and asynchronous message processing.

Inventory reservation, payment processing and fulfillment are planned extensions.

---

## 3. Users and Operators

### Business Customer

An authenticated business customer can create orders and retrieve order information within their authorized tenant.

Access to order operations is controlled through application authorization policies.

### Tenant Administrator

Tenant administration is a planned capability covering tenant configuration, user management and business permissions.

Dedicated tenant administration endpoints are not part of the current implementation.

### Platform Operator

The platform operator manages application deployments, infrastructure configuration and operational monitoring.

Operational responsibilities include investigating application failures, monitoring message-processing behavior and maintaining the Azure environment.

---

## 4. External Systems

### Microsoft Entra ID

Provides authentication and identity information for clients accessing protected API endpoints.

Tenant-aware authorization is enforced within the application.

### Azure Service Bus

Provides asynchronous message delivery between application messaging components.

### Azure Monitor and Application Insights

Collect application telemetry and infrastructure metrics used for monitoring and troubleshooting.

---

## 5. System Context Diagram

```text
 Business Customer             Platform Operator
         |                            |
         | API requests               | Operations
         v                            v
 +--------------------------------------------+
 |                                            |
 |             EuroTrade Cloud                |
 |                                            |
 |     Multi-tenant B2B Order Processing      |
 |                                            |
 +--------------------------------------------+
         |                            |
         | Authentication             | Telemetry
         v                            v
 Microsoft Entra ID             Azure Monitor
```

Internal application components, PostgreSQL and messaging infrastructure are described separately in the container architecture.

---

## 6. System Boundary

EuroTrade Cloud is responsible for order validation, tenant authorization, order persistence, reliable event publication and duplicate-message handling.

Authentication is delegated to Microsoft Entra ID. Application hosting, messaging and monitoring rely on Azure infrastructure.

The current system does not integrate with external payment processors, shipping providers or notification delivery services.

---

## 7. Planned Integrations

Future development may introduce inventory management, simulated payment processing, shipment orchestration and customer notifications.

Payment and shipping integrations are intended to demonstrate distributed workflows and compensating operations without requiring real financial or logistics transactions.

These capabilities are not part of the current implementation.

---

## 8. Related Documentation

- [Architecture overview](overview.md)
- [Container architecture](container.md)
- [Component architecture](component.md)
- [Identity architecture](identity.md)
- [Tenant isolation](tenant-isolation.md)
