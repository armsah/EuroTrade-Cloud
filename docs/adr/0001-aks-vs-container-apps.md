# ADR-0001: Choose AKS over Azure Container Apps

## Status

Accepted

## Date

2026-08-16

## Context

EuroTrade Cloud requires a container hosting platform that supports controlled deployments, workload authentication, health monitoring and application recovery.

Azure Kubernetes Service (AKS) and Azure Container Apps were considered.

The project also aims to demonstrate practical Kubernetes operations, including Helm deployments, resource management, networking and failure recovery.

## Decision

Use Azure Kubernetes Service as the primary container orchestration platform.

Terraform manages the Azure infrastructure, while Helm manages application deployment configuration.

The demonstration environment uses a cost-optimized configuration rather than a highly available production topology.

## Alternatives Considered

### Azure Container Apps

Azure Container Apps provides a managed container platform with lower operational overhead and simpler deployment.

It is suitable for HTTP APIs and event-driven workloads but abstracts Kubernetes infrastructure and operational controls.

### Azure Kubernetes Service

AKS provides direct control over Kubernetes deployments, services, health probes, node pools, resource allocation and scaling.

It also supports Helm, Azure Workload Identity and integration with Azure networking and monitoring services.

The additional control comes with greater infrastructure complexity and operational responsibility.

## Rationale

AKS was selected because Kubernetes deployment and operational behavior are explicit engineering objectives of the project.

The platform allows application health, replica management, container security and recovery behavior to be configured and evaluated directly.

Azure Container Apps remains a viable alternative if reducing operational complexity becomes more important than direct Kubernetes control.

## Consequences

AKS requires additional infrastructure configuration, security management, monitoring and cost control.

The current implementation deploys the ASP.NET Core API and background messaging workers together as a single application.

Independent service deployment may be introduced when scaling, ownership or failure-isolation requirements justify it.

The recorded Kubernetes recovery test restored two Ready application replicas in 12.12 seconds following intentional pod deletion.

This demonstrates application recovery under a controlled failure scenario rather than production-level availability.

## Related Documentation

- [Architecture overview](../architecture/overview.md)
- [Container architecture](../architecture/container.md)
- [Identity architecture](../architecture/identity.md)
- [Network architecture](../architecture/network.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Infrastructure costs](../cost/overview.md)
