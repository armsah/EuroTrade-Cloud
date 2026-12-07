# EuroTrade Cloud — Cost Overview

## 1. Overview

EuroTrade Cloud uses a cost-optimized Azure demonstration environment managed through Terraform.

Infrastructure costs depend on resource sizing, service tiers, deployment duration, workload volume and telemetry consumption.

The current cost model identifies infrastructure cost drivers rather than verified monthly expenditure.

---

## 2. Infrastructure Cost Drivers

| Azure service      | Primary cost drivers                        |
| ------------------ | ------------------------------------------- |
| Kubernetes Service | Node count, VM size and compute utilization |
| PostgreSQL         | Compute tier, storage and backup retention  |
| Service Bus        | Messaging tier and operation volume         |
| Container Registry | Image storage and registry tier             |
| Key Vault          | Secret operations                           |
| Azure Monitor      | Telemetry ingestion and retention           |
| Networking         | Private endpoints and data transfer         |

AKS and PostgreSQL are expected to account for a significant portion of the infrastructure cost.

Actual expenditure must be validated against Azure billing data.

---

## 3. Cost Management

Terraform provides reproducible infrastructure provisioning and removal, allowing the demonstration environment to be deployed when required.

Local development and PostgreSQL integration testing do not require continuously running Azure infrastructure.

Resource sizing should reflect measured workload requirements. Database capacity, Kubernetes utilization, messaging volume and telemetry ingestion should be reviewed before increasing infrastructure capacity.

Cost optimization must not compromise security, tenant isolation or data durability.

---

## 4. Cost Monitoring

Azure Cost Management should be used to review expenditure by resource, service and environment.

Resource tags support cost allocation and infrastructure ownership.

Budget alerts, telemetry retention policies and resource utilization monitoring should be configured according to operational requirements.

Unexpected cost increases should be investigated before additional capacity is provisioned.

---

## 5. Production Considerations

The demonstration environment does not represent a production cost baseline.

Production deployments would require additional capacity planning, availability configuration, backup validation, disaster recovery and operational monitoring.

Document storage, additional application services and API edge infrastructure would introduce further costs if implemented.

Production cost estimates should be based on representative workloads, including cost per tenant, cost per order and messaging volume.

---

## 6. Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Network architecture](../architecture/network.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Service level objectives](../testing/slo.md)
- [ADR-0001: AKS selection](../adr/0001-aks-vs-container-apps.md)
- [ADR-0003: PostgreSQL database](../adr/0003-postgresql-database.md)
- [Operational runbooks](../runbooks/overview.md)
