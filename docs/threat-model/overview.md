# EuroTrade Cloud — Threat Model

## 1. Overview

This threat model identifies security risks in EuroTrade Cloud, a multi-tenant order-processing application built with ASP.NET Core, PostgreSQL, Azure Service Bus and Azure Kubernetes Service (AKS).

The primary concerns are unauthorized access, tenant data exposure, message tampering, credential compromise and software supply-chain attacks.

The assessment covers the current order-processing implementation. Planned inventory, payment, fulfillment and document services are outside its scope.

---

## 2. Security Architecture

The application uses Microsoft Entra ID for API authentication, application-level authorization for tenant access and Azure Workload Identity for access to Azure resources.

```text
Client
  |
  | Entra ID access token
  v
ASP.NET Core API
  |
  | Authorization policy + tenant context
  v
Application Services
  |
  +----> PostgreSQL
  |        |
  |        +----> Transactional Outbox
  |
  +----> Azure Service Bus
             |
             v
       Background Consumer
             |
             v
         Durable Inbox
```

The API and messaging workers currently run within the same application deployment.

PostgreSQL and Azure Key Vault use private endpoints in the Azure development environment.

---

## 3. Trust Boundaries

| Boundary                  | Security requirement                                            |
| ------------------------- | --------------------------------------------------------------- |
| Client → API              | Validate authentication tokens, scopes and tenant claims        |
| API → Application         | Derive tenant context from the authenticated identity           |
| Application → PostgreSQL  | Enforce tenant-scoped data access and transactional consistency |
| Application → Service Bus | Restrict broker access and validate supported event types       |
| Service Bus → Consumer    | Handle invalid messages, retries and duplicate delivery         |
| AKS → Azure resources     | Use Workload Identity and least-privilege RBAC                  |
| CI/CD → Release artifacts | Validate builds, dependencies and artifact integrity            |

These controls protect different boundaries. Authentication alone does not establish authorization to access another tenant's resources.

---

## 4. Threats and Mitigations

| Threat                          | Implemented mitigation                                               | Remaining risk                                       |
| ------------------------------- | -------------------------------------------------------------------- | ---------------------------------------------------- |
| Cross-tenant order access       | Tenant-scoped repository queries and authorization tests             | Application query defects                            |
| Missing or invalid tenant claim | Authorization policies reject invalid tenant context                 | Incorrect future policy configuration                |
| Unauthorized API operations     | Separate `Orders.Read` and `Orders.Write` scopes                     | Compromised valid identities                         |
| Duplicate order creation        | Tenant-scoped idempotency records and database constraints           | Incorrect future business operations                 |
| Duplicate message processing    | Durable inbox keyed by message identifier                            | Side effects added without idempotency               |
| Invalid Service Bus messages    | Supported event-type checks and dead-letter handling                 | Malicious but structurally valid events              |
| Message publication failure     | Transactional outbox, retries and failure logging                    | Permanently failed messages requiring investigation  |
| Compromised Azure credentials   | Workload Identity and Azure RBAC                                     | Excessive permissions or identity compromise         |
| Database credential exposure    | Kubernetes Secret for the connection string                          | Secret access and rotation risks                     |
| Container compromise            | Non-root execution, restricted capabilities and read-only filesystem | Runtime or dependency vulnerabilities                |
| Vulnerable dependencies         | CodeQL analysis and dependency review in GitHub Actions              | Vulnerabilities not detected by automated scanning   |
| Release artifact tampering      | SPDX SBOM, SHA-256 checksums and artifact attestations               | Compromised workflow or trusted build environment    |
| Denial of service               | Kubernetes resource limits, health probes and multiple replicas      | Resource exhaustion and insufficient edge protection |

Mitigations reduce risk but do not guarantee that the associated threat has been eliminated.

---

## 5. Tenant Isolation

The current architecture uses a shared PostgreSQL database with logical tenant isolation.

Protected API operations require an authenticated principal, the appropriate scope and a valid `tenant_id` claim.

Tenant context is obtained from the authenticated identity rather than an arbitrary tenant identifier supplied in the request.

Order retrieval filters by both tenant ID and order ID. Automated tests verify that one tenant cannot retrieve another tenant's orders.

PostgreSQL Row-Level Security is not currently implemented. Tenant isolation therefore depends on consistent authorization and data-access logic.

---

## 6. Messaging Security

Azure Service Bus uses identity-based authentication through `DefaultAzureCredential`.

The publisher sends supported order events with message identifiers and distributed tracing information.

The consumer:

- Deserializes supported event types.
- Dead-letters invalid or unsupported events.
- Records processed message identifiers in the durable inbox.
- Completes successful messages and abandons processing failures for retry.

The current `OrderCreated` consumer records receipt of the event. It does not independently verify the event's tenant ownership against the originating order.

Future consumers that modify tenant-owned business records must validate the relationship between the event, tenant and target resource before applying changes.

Broker permissions should remain limited to the operations required by each workload.

---

## 7. Infrastructure and Supply-Chain Security

The Azure deployment uses AKS, Azure Container Registry, PostgreSQL, Key Vault and Service Bus.

Implemented infrastructure controls include:

- Azure Workload Identity and RBAC.
- Private endpoints for PostgreSQL and Key Vault.
- Non-root containers with restricted Linux capabilities.
- Read-only container filesystems.
- Kubernetes readiness and liveness probes.
- Resource requests and limits.

GitHub Actions runs automated builds and tests. The security workflow includes CodeQL analysis and dependency review for pull requests.

The release workflow generates an SPDX software bill of materials, checksums and artifact attestations.

These controls do not establish comprehensive container vulnerability scanning, protected-branch enforcement or continuous security monitoring.

---

## 8. Residual Risks and Future Work

The most significant remaining risks are application-level tenant isolation defects, compromised privileged identities, vulnerable dependencies and insufficient operational detection.

Further security work should prioritize:

- Defense-in-depth database isolation, including evaluating PostgreSQL Row-Level Security.
- Stronger validation of tenant ownership in message consumers.
- Explicit authorization and auditing for future administrative operations.
- Credential rotation and recovery procedures.
- Rate limiting, edge protection and resource-exhaustion testing.
- Security alerting, incident response exercises and broader vulnerability assessment.

Security requirements must be reassessed when new business services or data stores are introduced.

---

## 9. Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Identity architecture](../architecture/identity.md)
- [Network architecture](../architecture/network.md)
- [Tenant isolation](../architecture/tenant-isolation.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Testing strategy](../testing/strategy.md)
- [Operational runbooks](../runbooks/overview.md)
- [Tenant isolation decision](../adr/0004-tenant-isolation.md)
