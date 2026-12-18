# Infra-as-Code — Planned, Not Yet Implemented

The Kubernetes manifests in `deploy/k8s/` assume an existing AKS (or any
Kubernetes 1.28+) cluster, an existing PostgreSQL instance (e.g. Azure
Database for PostgreSQL Flexible Server), and an existing Service Bus
namespace. None of that infrastructure is provisioned by this repository yet.

## Planned: Bicep module layout

```
infra/
  main.bicep                 # subscription-scope entry point
  modules/
    resource-group.bicep
    aks-cluster.bicep         # or: reference an existing cluster
    postgres-flexible.bicep   # Azure Database for PostgreSQL Flexible Server
    service-bus.bicep         # namespace + topic + subscription
    key-vault.bicep           # connection strings, API keys
    container-registry.bicep  # ACR for the api image
  main.bicepparam
```

Key decisions to make before writing it:

- **Identity**: the API pod should authenticate to Postgres and Service Bus
  via Azure AD Workload Identity rather than connection-string secrets once
  the cluster supports it — the current `Secret`-based wiring in
  `deployment.yaml` is the interim approach.
- **Networking**: whether Postgres is reachable via private endpoint only
  (recommended) or public access + firewall rules for the pilot.
- **Per-environment parameter files**: `main.dev.bicepparam`,
  `main.staging.bicepparam`, `main.prod.bicepparam` — database SKU, replica
  count, and HPA bounds will differ per environment.

## Alternative: Terraform

If the org standardizes on Terraform instead of Bicep, the equivalent module
boundaries apply (`azurerm_postgresql_flexible_server`,
`azurerm_servicebus_namespace`, `azurerm_kubernetes_cluster` or a data
source against an existing one, `azurerm_container_registry`). Pick one
tool — don't maintain both for the same resources.

This file intentionally contains no runnable IaC yet; see the README's
"Planned Post-Submission Milestones" for sequencing.
