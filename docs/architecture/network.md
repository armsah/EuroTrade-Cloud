# EuroTrade Cloud — Network Architecture

## 1. Overview

The EuroTrade Cloud development environment uses a dedicated Azure Virtual Network, separate subnets, Azure Private Link and Private DNS.

PostgreSQL and Azure Key Vault are configured for private connectivity. The infrastructure is managed through Terraform and deployed in the West Europe region.

---

## 2. Network Architecture

```mermaid
flowchart TB
    subgraph VNET["Virtual Network — 10.20.0.0/16"]
        subgraph AKS_SUBNET["AKS Subnet — 10.20.1.0/24"]
            AKS["Azure Kubernetes Service"]
        end

        subgraph PE_SUBNET["Private Endpoint Subnet — 10.20.2.0/24"]
            PE_KV["Key Vault Private Endpoint"]
            PE_PG["PostgreSQL Private Endpoint"]
        end
    end

    KV["Azure Key Vault"]
    PG["PostgreSQL Flexible Server"]
    ACR["Azure Container Registry"]
    LAW["Log Analytics Workspace"]
    DNS_KV["Key Vault Private DNS"]
    DNS_PG["PostgreSQL Private DNS"]

    AKS --> PE_KV
    AKS --> PE_PG
    PE_KV --> KV
    PE_PG --> PG
    DNS_KV -.-> PE_KV
    DNS_PG -.-> PE_PG
    AKS -->|"Image pull"| ACR
    AKS -->|"Monitoring"| LAW
```

---

## 3. Virtual Network and Subnet

The development environment uses the following network configuration:

| Component               | Name                     | Address range  |
| ----------------------- | ------------------------ | -------------- |
| Virtual Network         | `vnet-eurotrade-dev`     | `10.20.0.0/16` |
| AKS subnet              | `snet-aks`               | `10.20.1.0/24` |
| Private Endpoint subnet | `snet-private-endpoints` | `10.20.2.0/24` |

AKS nodes and private endpoints are placed in separate subnets within the same Virtual Network.

---

## 4. Private Connectivity

### Azure Key Vault

Key Vault uses Azure Private Link and RBAC authorization.

| Configuration         | Value                             |
| --------------------- | --------------------------------- |
| Resource              | `eurotradedevkv`                  |
| Private Endpoint      | `pe-keyvault`                     |
| Private DNS zone      | `privatelink.vaultcore.azure.net` |
| Public network access | Disabled in Terraform             |
| RBAC authorization    | Enabled                           |

The Terraform configuration includes:

```hcl
rbac_authorization_enabled     = true
public_network_access_enabled = false
```

### PostgreSQL

Azure Database for PostgreSQL Flexible Server is configured with public network access disabled.

| Configuration         | Value                                     |
| --------------------- | ----------------------------------------- |
| Resource              | `eurotrade-dev-postgresql`                |
| Private Endpoint      | `pe-postgresql`                           |
| Private DNS zone      | `privatelink.postgres.database.azure.com` |
| Public network access | Disabled                                  |

Application database connections use private connectivity through the Virtual Network.

---

## 5. Private DNS

The following Private DNS zones provide name resolution for the private endpoints:

```text
privatelink.vaultcore.azure.net
privatelink.postgres.database.azure.com
```

Both zones are managed through Terraform and linked to `vnet-eurotrade-dev`.

Applications continue to use the service hostname while DNS resolves them to the corresponding private endpoint addresses.

---

## 6. Container Registry

The application images are stored in Azure Container Registry.

```text
eurotradedevacr.azurecr.io
```

AKS uses an `AcrPull` role assignment to retrieve container images without requiring registry administrator credentials.

Registry authentication through Azure RBAC is separate from network-level access restrictions.

---

## 7. Monitoring

The AKS cluster is connected to the Log Analytics workspace:

```text
law-eurotrade-dev
```

Azure Monitor and Container Insights provide infrastructure monitoring and operational visibility.

Application-level observability is handled through OpenTelemetry and Application Insights.

---

## 8. Infrastructure Resources

| Resource type               | Resource name              |
| --------------------------- | -------------------------- |
| Resource Group              | `rg-eurotrade-dev`         |
| Virtual Network             | `vnet-eurotrade-dev`       |
| AKS                         | `aks-eurotrade-dev`        |
| Container Registry          | `eurotradedevacr`          |
| Key Vault                   | `eurotradedevkv`           |
| PostgreSQL                  | `eurotrade-dev-postgresql` |
| Log Analytics               | `law-eurotrade-dev`        |
| Key Vault Private Endpoint  | `pe-keyvault`              |
| PostgreSQL Private Endpoint | `pe-postgresql`            |

Infrastructure definitions are maintained in `infra/`.

---

## 9. Infrastructure Validation

The private connectivity infrastructure was validated using Terraform and Azure CLI.

### Terraform Validation

```text
Success! The configuration is valid.
```

The final Terraform plan reported:

```text
No changes. Your infrastructure matches the configuration.
```

### Azure Resource Verification

| Resource                    | Recorded result                       |
| --------------------------- | ------------------------------------- |
| AKS                         | Provisioning succeeded, Running       |
| Container Registry          | Provisioning succeeded                |
| PostgreSQL                  | Ready, public network access disabled |
| Key Vault Private Endpoint  | Provisioning succeeded                |
| PostgreSQL Private Endpoint | Provisioning succeeded                |

These results describe the previously validated deployment. They do not indicate that the Azure environment is currently running.

---

## 10. Security and Limitations

Private endpoints restrict network access to PostgreSQL and Key Vault. Azure RBAC and Workload Identity provide separate identity-based access controls.

The private endpoint configuration described here applies specifically to PostgreSQL and Key Vault. It does not imply that every Azure service or the AKS control plane is privately accessible.

The development environment is cost-optimized. A continuously operated production deployment would require further network security, availability and recovery validation.

---

## 11. Related Documentation

- [Architecture overview](overview.md)
- [Container architecture](container.md)
- [Identity architecture](identity.md)
- [Threat model](../threat-model/overview.md)
- [Infrastructure costs](../cost/overview.md)
