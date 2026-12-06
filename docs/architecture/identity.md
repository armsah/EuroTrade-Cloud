# EuroTrade Cloud - Identity Architecture

## 1. Overview

EuroTrade Cloud uses Microsoft Entra ID for API authentication and Azure Workload Identity for application access to Azure resources.

Client authentication, tenant authorization and workload authentication are handled separately.

The AKS workload authenticates to Azure resources through OIDC federation without requiring an Azure client secret.

---

## 2. API Authentication and Authorization

Microsoft Entra ID provides access tokens for clients accessing protected API endpoints.

The ASP.NET Core API uses Microsoft Identity Web to validate incoming tokens.

Order read and write operations are protected by separate authorization policies. Tenant context is resolved within the application and used to restrict access to tenant-scoped resources.

Further details are documented in [Tenant Isolation](tenant-isolation.md).

---

## 3. Workload Identity

The EuroTrade API runs on AKS using a Kubernetes ServiceAccount associated with a Microsoft Entra federated identity credential.

```text
EuroTrade API Pod
        |
        v
Kubernetes ServiceAccount
        |
        | Projected OIDC token
        v
Microsoft Entra ID
        |
        | Azure access token
        v
Authorized Azure Resources
```

The Kubernetes Deployment uses the following pod label:

```yaml
azure.workload.identity/use: "true"
```

The application uses the `eurotrade` ServiceAccount.

The projected federated token is available at:

```text
/var/run/secrets/azure/tokens/azure-identity-token
```

Workload Identity injects the following environment variables:

```text
AZURE_CLIENT_ID
AZURE_TENANT_ID
AZURE_FEDERATED_TOKEN_FILE
AZURE_AUTHORITY_HOST
```

Azure Identity libraries use this configuration to authenticate the workload.

Access to Azure resources is controlled through Azure RBAC.

---

## 4. Azure Key Vault

Azure Key Vault stores application secrets outside the source code and container image.

The demo environment uses the following configuration:

```text
KeyVault__Name=eurotradedevkv
```

The application accesses Key Vault through `DefaultAzureCredential`, using the federated workload identity when deployed to AKS.

---

## 5. Database Credentials

The PostgreSQL connection string is supplied through a Kubernetes Secret.

| Configuration        | Value                         |
| -------------------- | ----------------------------- |
| Secret name          | `eurotrade-ordersdb`          |
| Secret key           | `connectionString`            |
| Environment variable | `ConnectionStrings__OrdersDb` |

This keeps the database connection string outside the application source code and Helm Deployment template.

Azure resource authentication uses Workload Identity, but PostgreSQL still uses connection-string credentials. The current deployment is therefore not entirely passwordless.

---

## 6. Deployment Verification

Workload Identity was verified during the AKS deployment phase.

The recorded verification results include:

- Workload Identity environment variables injected into the application pods.
- Two application replicas reaching the Ready state.
- Successful HTTP 200 health response.
- Kubernetes Service routing requests to both application pods.

These results describe the previously validated demo deployment rather than the current availability of the Azure environment.

---

## 7. Security Considerations

The application does not require an Azure client secret for workload authentication.

Azure RBAC restricts access to authorized resources. Database credentials remain a separate security concern and must be protected through Kubernetes Secret access controls and appropriate credential rotation.

Tenant authorization is enforced within the application independently of Azure infrastructure permissions.

---

## 8. Related Documentation

- [Architecture overview](overview.md)
- [Container architecture](container.md)
- [Network architecture](network.md)
- [Tenant isolation](tenant-isolation.md)
- [Threat model](../threat-model/overview.md)
