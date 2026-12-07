# EuroTrade Cloud

**Production-oriented multi-tenant B2B order-processing platform built with .NET and Azure.**

EuroTrade Cloud demonstrates my approach to designing a reliable enterprise application, focusing on transactional consistency, asynchronous messaging, concurrency, failure handling and tenant isolation.

The application follows Clean Architecture and uses PostgreSQL, Azure Service Bus, AKS, Terraform and Helm. The transactional outbox coordinates database transactions with message publication, while idempotent processing handles duplicate message delivery.

Security and operational concerns are addressed through Microsoft Entra ID, Workload Identity, tenant-aware authorization, container hardening and OpenTelemetry.

The project applies production-oriented engineering practices, although the Azure demo environment is cost-optimized rather than configured for full production availability.

## 1. What problem is solved?

Order processing in a distributed environment requires coordination between database transactions and asynchronous messaging. An order may be committed successfully even when message publication fails. Messages may also be delivered more than once during retries or application restarts.

EuroTrade Cloud addresses these scenarios through transactional persistence, reliable message publication, idempotent processing and tenant-level resource isolation.

The current implementation covers order creation and lifecycle management, PostgreSQL persistence, Azure Service Bus integration, authentication, authorization and supporting deployment infrastructure.

## 2. What is the architecture?

EuroTrade Cloud follows Clean Architecture within a single deployable .NET application hosted on Azure Kubernetes Service (AKS).

```mermaid
flowchart TB
    Client["B2B Business Clients"]
    Entra["Microsoft Entra ID"]

    Client -->|"Authentication"| Entra
    Client -->|"Authenticated API requests"| API

    subgraph Azure["Microsoft Azure — West Europe"]
        subgraph AKS["Azure Kubernetes Service"]
            subgraph App["EuroTrade Cloud — .NET 10"]
                API["ASP.NET Core API<br/>Tenant-aware Authorization"]
                Core["Application and Domain<br/>Order Processing and Business Rules"]
                Infra["Infrastructure<br/>EF Core and Messaging"]
                Worker["Background Workers<br/>Outbox Publisher and Message Consumer"]

                API --> Core
                Core --> Infra
            end
        end

        DB[("Azure PostgreSQL<br/>Orders · Outbox · Inbox · Idempotency")]
        SB["Azure Service Bus<br/>Retries and Dead-lettering"]
        KV["Azure Key Vault"]
        ACR["Azure Container Registry"]
        OBS["Azure Monitor<br/>Application Insights"]
        WI["Azure Workload Identity"]

        Infra -->|"Transactional persistence via Private Link"| DB
        Worker <-->|"Outbox and Inbox"| DB
        Worker -->|"Publish events"| SB
        SB -->|"Consume events"| Worker

        WI -.->|"Secure resource access"| App
        App -.->|"Private connectivity"| KV
        ACR -->|"Container images"| AKS
        App -.->|"OpenTelemetry"| OBS
    end

    TF["Terraform"] -.->|"Provision"| Azure
    Helm["Helm"] -.->|"Deploy"| AKS

    classDef client fill:#F1F5F9,stroke:#64748B,color:#1E293B
    classDef app fill:#DBEAFE,stroke:#2563EB,color:#1E3A8A
    classDef data fill:#DCFCE7,stroke:#16A34A,color:#14532D
    classDef security fill:#FEF3C7,stroke:#D97706,color:#78350F
    classDef ops fill:#F3E8FF,stroke:#9333EA,color:#581C87

    class Client,TF,Helm client
    class API,Core,Infra,Worker app
    class DB,SB data
    class Entra,WI,KV security
    class ACR,OBS ops
```

The application is organized into four layers:

- Domain: business entities and rules.
- Application: use cases and interfaces.
- Infrastructure: persistence, messaging and external integrations.
- API: HTTP endpoints and request handling.

Architecture tests enforce dependency boundaries between the layers.

PostgreSQL handles transactional persistence, while Azure Service Bus provides asynchronous messaging. The application is deployed to Azure Kubernetes Service (AKS), with infrastructure provisioned through Terraform and Kubernetes resources managed through Helm.

Microsoft Entra ID provides authentication, Azure Workload Identity and RBAC control access to Azure resources, and Azure Key Vault handles secret management.

Architecture documentation and design decisions are maintained in [docs/architecture](docs/architecture) and [docs/adr](docs/adr).

## 3. What senior engineering problems are solved?

### Transactional consistency

Orders and their corresponding outbox events are persisted in the same PostgreSQL transaction. A background publisher sends pending events to Azure Service Bus after the transaction commits. Failed publications remain available for retry.

### Idempotency and concurrency

The system assumes at-least-once message delivery. If the application crashes after publishing a message but before updating the outbox record, the message may be published again.

A durable inbox prevents duplicate business operations. Idempotent order creation and PostgreSQL concurrency controls handle repeated requests and concurrent processing.

### Failure handling

Message processing supports retries, poison-message handling and dead-lettering. Integration tests using Testcontainers cover concurrent outbox publishers, duplicate delivery, transaction rollback and publication failures against PostgreSQL.

### Security

Authentication and tenant-level authorization are handled separately. Tenant ownership is determined through trusted application context rather than untrusted request data.

Azure workloads authenticate through Workload Identity and RBAC without embedded long-lived Azure credentials.

Containers run as non-root with a read-only root filesystem, dropped Linux capabilities, disabled privilege escalation and the default seccomp profile.

### Observability

OpenTelemetry trace context is preserved in outbox records and restored during message publication, allowing asynchronous processing to be correlated with the original HTTP request.

Application metrics include:

| Metric                           | Description                 |
| -------------------------------- | --------------------------- |
| `orders_created_total`           | Successfully created orders |
| `outbox_pending_messages`        | Unpublished outbox records  |
| `outbox_publish_failures_total`  | Failed publication attempts |
| `message_processing_duration`    | Message processing duration |
| `inbox_duplicate_messages_total` | Duplicate messages detected |
| `dead_lettered_messages_total`   | Dead-lettered messages      |

Azure Monitor provides infrastructure metrics, including queue depth, dead-letter queue depth, broker errors and throttling.

## 4. How can I run or inspect the demo?

### Prerequisites

- .NET 10 SDK
- Git
- Docker
- Helm
- Azure CLI for Azure integrations

### Build and test

```bash
git clone https://github.com/armsah/EuroTrade-Cloud.git
cd EuroTrade-Cloud
dotnet build
dotnet test
```

Docker is required for PostgreSQL integration tests using Testcontainers.

The test suite covers domain logic, application behavior, architecture dependencies, tenant isolation, authorization, idempotency, concurrency and failure handling.

### Kubernetes deployment

```bash
helm lint ./deploy/helm/eurotrade
helm template eurotrade ./deploy/helm/eurotrade
```

### Azure infrastructure

Terraform configurations are maintained in `infra/`, and the Helm chart is located in `deploy/helm/eurotrade/`.

The Azure environment includes AKS, PostgreSQL, Service Bus, Key Vault, Azure Container Registry, private networking and Azure Monitor / Application Insights.

The environment is intended to be provisioned for demonstrations and destroyed afterward to limit recurring infrastructure costs.

Additional documentation is available under [docs](docs/), including operational runbooks, testing strategy, threat modeling, infrastructure costs and release procedures.

## 5. Current limitations and next milestones

The current implementation covers order processing and the supporting messaging, security, observability and deployment infrastructure.

The next development milestone is to extend the order lifecycle with inventory reservation, payment processing and fulfillment, coordinated through saga orchestration with persistent workflow state and compensating transactions.

The Azure demo environment is not configured for production-level availability. A continuously operated production deployment would require multi-node AKS, availability-zone distribution, horizontal and cluster autoscaling, pod topology constraints, PostgreSQL high availability and tested recovery procedures.

Operational SLOs, alerting, further capacity testing and cross-service observability would also require further development.
