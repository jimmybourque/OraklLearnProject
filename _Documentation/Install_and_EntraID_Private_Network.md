# Install and Publish with Microsoft Entra ID Private Network

## Overview

This page explains how to install, build, debug, Dockerize, configure, and publish `AIBookGenerator` with:

- Microsoft Entra ID for authentication
- A Microsoft Entra Private Network Connector / Application Proxy style setup for external access

This page is intentionally shorter than the other documentation pages. It focuses only on the deployment path and reuses the existing wiki content instead of duplicating it.

> [!NOTE]
> The application can also run in Kubernetes, but Kubernetes manifests and deployment procedures are not documented on this page.

Use this page together with the existing wiki pages:

- [Infrastructure](https://github.com/jimmybourque/OraklLearnProject/wiki/1.1.-Infrastructure)
- [WebApi](https://github.com/jimmybourque/OraklLearnProject/wiki/C.1.-WebApi-configuration)
- [Admin](https://github.com/jimmybourque/OraklLearnProject/wiki/C.2.-AdminAPI-configuration)
- [Generator](https://github.com/jimmybourque/OraklLearnProject/wiki/C.3.-Generator-configuration)
- [Indexer](https://github.com/jimmybourque/OraklLearnProject/wiki/C.4.-Indexer-configuration)
- [Catalog](https://github.com/jimmybourque/OraklLearnProject/wiki/C.5.-Catalog-configuration)
- [Entra App Registrations and Delegated Scope](/abs/path/C:/Projects/OraklLearnProject/Entra_App_Registrations_and_Delegated_Scope.md)

> [!NOTE]
> This document is based on the current solution and its existing files, especially:
> `JbtiEvolution.OraklLearn.sln`, `docker-compose.yml`, `build-docker-images.ps1`, `JbtiEvolution.OraklLearn.slnLaunch.user`, the `appsettings.json` files, the `.containers-envs` files, and the current `AzureAdRegistration.cs` authentication middleware.

## Deployment Sequence

Follow the operations in this order:

1. [Prerequisites](#1-prerequisites)
2. [Prepare Inputs and Secrets](#2-prepare-inputs-and-secrets)
3. [Clone and Build the Solution](#3-clone-and-build-the-solution)
4. [Create the Microsoft Entra App Registrations](#4-create-the-microsoft-entra-app-registrations)
5. [Configure the Existing Application Settings](#5-configure-the-existing-application-settings)
6. [Run Locally with Visual Studio](#6-run-locally-with-visual-studio)
7. [Run with Docker Compose](#7-run-with-docker-compose)
8. [Publish Through the Entra Private Network Connector](#8-publish-through-the-entra-private-network-connector)
9. [Build Docker Images](#9-build-docker-images)
10. [Validation Checklist](#10-validation-checklist)

## Solution Scope

The solution contains several projects, but only a few are directly involved in user access and private network publishing:

| Project | Role |
|---|---|
| `JbtiEvolution.OraklLearn.API` | Public user portal and protected user features |
| `JbtiEvolution.OraklLearn.AdminAPI` | Admin web interface |
| `JbtiEvolution.OraklLearn.Catalog` | Protected backend API used by the portal and admin site |
| `JbtiEvolution.OraklLearn.Generator.Host` | Background generator workers |
| `JbtiEvolution.OraklLearn.Indexer` | Background index and integrity worker |

The current `docker-compose.yml` exposes these host ports:

| Service | Host port |
|---|---:|
| Portal (`JbtiEvolution.OraklLearn.API`) | `9500` |
| Admin (`JbtiEvolution.OraklLearn.AdminAPI`) | `9501` |
| Catalog (`JbtiEvolution.OraklLearn.Catalog`) | `9502` |

## Simplified Architecture

```text
Internet users
    |
    v
Microsoft Entra ID
    |
    v
Microsoft Entra application proxy / private network connector
    |
    +--> <PORTAL_EXTERNAL_URL> --> <PORTAL_INTERNAL_URL> --> JbtiEvolution.OraklLearn.API
    |
    +--> <ADMIN_EXTERNAL_URL>  --> <ADMIN_INTERNAL_URL>  --> JbtiEvolution.OraklLearn.AdminAPI

JbtiEvolution.OraklLearn.API and JbtiEvolution.OraklLearn.AdminAPI
    |
    v
JbtiEvolution.OraklLearn.Catalog
    |
    v
Azure Storage / Azure Service Bus / background workers
```

## Recommended Publishing Model

Use the following model for this solution:

| Component | Exposure |
|---|---|
| `JbtiEvolution.OraklLearn.API` | Published externally |
| `JbtiEvolution.OraklLearn.AdminAPI` | Keep private if possible; publish externally only if required |
| `JbtiEvolution.OraklLearn.Catalog` | Internal only |
| `JbtiEvolution.OraklLearn.Generator.Host` | Internal only |
| `JbtiEvolution.OraklLearn.Indexer` | Internal only |

> [!WARNING]
> Do not expose `Catalog`, `Generator.Host`, or `Indexer` directly to the internet.

## 1. Prerequisites

| Tool or component | Purpose | Official link |
|---|---|---|
| Git | Clone the repository | [https://git-scm.com/downloads](https://git-scm.com/downloads) |
| .NET 8 SDK | Build and run the solution | [https://learn.microsoft.com/en-us/dotnet/core/install/](https://learn.microsoft.com/en-us/dotnet/core/install/) |
| Visual Studio (latest stable release) | Local development and debugging | [https://visualstudio.microsoft.com/downloads/](https://visualstudio.microsoft.com/downloads/) |
| Docker Desktop for Windows | Run the provided Docker Compose stack | [https://docs.docker.com/desktop/setup/install/windows-install/](https://docs.docker.com/desktop/setup/install/windows-install/) |
| Azure CLI | Optional Azure scripting | [https://learn.microsoft.com/en-us/cli/azure/install-azure-cli](https://learn.microsoft.com/en-us/cli/azure/install-azure-cli) |
| Microsoft Entra admin center | App registrations, enterprise apps, connector configuration | [https://learn.microsoft.com/en-us/entra/fundamentals/entra-admin-center](https://learn.microsoft.com/en-us/entra/fundamentals/entra-admin-center) |
| Microsoft Entra private network connector | Connector installation and operations | [https://learn.microsoft.com/en-us/entra/global-secure-access/concept-connectors](https://learn.microsoft.com/en-us/entra/global-secure-access/concept-connectors) |
| Microsoft Entra application proxy publishing | Publish internal web applications | [https://learn.microsoft.com/en-us/entra/identity/app-proxy/application-proxy-add-on-premises-application](https://learn.microsoft.com/en-us/entra/identity/app-proxy/application-proxy-add-on-premises-application) |
| Microsoft identity platform | App registration and token flow | [https://learn.microsoft.com/en-us/entra/identity-platform/](https://learn.microsoft.com/en-us/entra/identity-platform/) |

Project-specific prerequisites:

- A Windows host able to run Windows containers
- Docker configured in Windows container mode
- An Azure Storage account
- Azure Service Bus queues
- An inference provider and credentials for the Generator service
- A Microsoft Entra tenant
- Internal DNS or reachable internal hostnames for the portal and admin backends

## 2. Prepare Inputs and Secrets

Before running or publishing the solution, prepare the deployment inputs below.

### Placeholders

Use placeholders where tenant-specific values are not yet known:

- `<TENANT_ID>`
- `<CLIENT_ID>`
- `<CLIENT_SECRET>`
- `<PORTAL_INTERNAL_URL>`
- `<ADMIN_INTERNAL_URL>`
- `<PORTAL_EXTERNAL_URL>`
- `<ADMIN_EXTERNAL_URL>`
- `<CATALOG_INTERNAL_URL>`

### Internal and external URLs

For a Docker host using the current `docker-compose.yml`, the internal targets are typically based on:

```text
http://orakllearn-host:9500
http://orakllearn-host:9501
```

Use these placeholders in the rest of this page:

- Portal internal: `http://<PORTAL_INTERNAL_URL>`
- Admin internal: `http://<ADMIN_INTERNAL_URL>`
- Portal external: `https://<PORTAL_EXTERNAL_URL>`
- Admin external: `https://<ADMIN_EXTERNAL_URL>`

### Configuration files

Reuse the existing project configuration model:

- `appsettings.json`
- `appsettings.secrets.json`
- `.containers-envs`
- `.containers-envs-secrets`

For a Visual Studio run, configure the existing local secret files for the five startup projects before pressing **Start**:

- `JbtiEvolution.OraklLearn.API/appsettings.secrets.json`
- `JbtiEvolution.OraklLearn.AdminAPI/appsettings.secrets.json`
- `JbtiEvolution.OraklLearn.Catalog/appsettings.secrets.json`
- `JbtiEvolution.OraklLearn.Generator.Host/appsettings.secrets.json`
- `JbtiEvolution.OraklLearn.Indexer/appsettings.secrets.json`

### Secret files

Secret files must stay grouped with the deployment preparation step because they are required before local, Docker, or published runs.

Secret files in this project include:

- `appsettings.secrets.json`
- `.containers-envs-secrets/api_secrets.env`
- `.containers-envs-secrets/admin_secrets.env`
- `.containers-envs-secrets/catalog_secrets.env`
- `.containers-envs-secrets/generator_secrets.env`
- `.containers-envs-secrets/indexer_secrets.env`

> [!WARNING]
> Secret files such as `appsettings.secrets.json` and the files under `.containers-envs-secrets` must be stored securely. Keep them outside normal source control workflows, restrict access to administrators or deployment operators only, and prefer a secure secret store or protected deployment pipeline whenever possible.

## 3. Clone and Build the Solution

### Clone the repository

```bash
git clone <REPOSITORY_URL>
cd AIBookGenerator
```

### Build the solution

```bash
dotnet restore JbtiEvolution.OraklLearn.sln
dotnet build JbtiEvolution.OraklLearn.sln -c Debug
```

## 4. Create the Microsoft Entra App Registrations

For the detailed Entra registration procedure, including how to create a custom delegated API scope such as `access_as_user`, see [Entra_App_Registrations_and_Delegated_Scope.md](/abs/path/C:/Projects/OraklLearnProject/Entra_App_Registrations_and_Delegated_Scope.md).

Keep the Entra setup as simple as possible. For this solution, create three app registrations:

| App registration | Used by |
|---|---|
| Portal web app | `JbtiEvolution.OraklLearn.API` |
| Admin web app | `JbtiEvolution.OraklLearn.AdminAPI` |
| Catalog API | `JbtiEvolution.OraklLearn.Catalog` |

The portal and admin site both authenticate users and then call the protected Catalog API.  
That means:

- the portal needs its own web app registration
- the admin site needs its own web app registration
- the Catalog API needs its own API registration and delegated scope

### Redirect URIs

The current code uses `/signin-oidc` and supports absolute callback URLs when the app is behind Application Proxy.

Use these redirect URI patterns:

| App | Local | Published |
|---|---|---|
| Portal | `https://localhost:31443/signin-oidc` | `https://<PORTAL_EXTERNAL_URL>/signin-oidc` |
| Admin | `https://localhost:32443/signin-oidc` | `https://<ADMIN_EXTERNAL_URL>/signin-oidc` |

### Catalog delegated scope

The Catalog registration must expose a delegated scope, for example:

```text
api://<CATALOG_API_CLIENT_ID>/access_as_user
```

Then configure the portal and admin application to request that Catalog scope.

> [!NOTE]
> The detailed Entra and downstream API settings already exist in the `WebApi`, `Admin`, and `Catalog` wiki pages listed above.

## 5. Configure the Existing Application Settings

This section groups all deployment-related configuration keys in one place.

Populate the existing environment files:

- `.containers-envs/api.env`
- `.containers-envs/admin.env`
- `.containers-envs/catalog.env`
- `.containers-envs/generator.env`
- `.containers-envs/indexer.env`
- `.containers-envs-secrets/api_secrets.env`
- `.containers-envs-secrets/admin_secrets.env`
- `.containers-envs-secrets/catalog_secrets.env`
- `.containers-envs-secrets/generator_secrets.env`
- `.containers-envs-secrets/indexer_secrets.env`

For a complete application run, configure the existing settings for Azure Blob Storage, Azure Service Bus, and the generator inference provider as documented by the module pages at the top of this page. Do not change the queue or container names unless the corresponding module configuration is updated consistently.

For Entra publishing, the most important keys are:

| Key | Why it matters |
|---|---|
| `AzureAd__TenantId` | Microsoft Entra tenant |
| `AzureAd__ClientId` | Current application registration |
| `AzureAd__ClientSecret` | Confidential client secret |
| `AzureAd__CallbackPath` | OIDC callback route or absolute published callback URL |
| `AzureAd__Audience` | Token audience |
| `Catalog__BaseUrl` | Internal Catalog API URL |
| `Catalog__Scopes__0` | Delegated scope used to call Catalog |
| `ApiSettings__AdminPortalUrl` | URL used by the user-facing portal to point to admin |
| `AppSettings__LogoutRedirectUrl` | Admin logout redirect target |

### Typical published values

Portal:

```dotenv
AzureAd__TenantId=<TENANT_ID>
AzureAd__ClientId=<PORTAL_CLIENT_ID>
AzureAd__ClientSecret=<PORTAL_CLIENT_SECRET>
AzureAd__CallbackPath=https://<PORTAL_EXTERNAL_URL>/signin-oidc
Catalog__BaseUrl=http://jbtievolution.orakllearn-catalog:8080
Catalog__Scopes__0=api://<CATALOG_API_CLIENT_ID>/access_as_user
```

Admin:

```dotenv
AzureAd__TenantId=<TENANT_ID>
AzureAd__ClientId=<ADMIN_CLIENT_ID>
AzureAd__ClientSecret=<ADMIN_CLIENT_SECRET>
AzureAd__CallbackPath=https://<ADMIN_EXTERNAL_URL>/signin-oidc
Catalog__BaseUrl=http://jbtievolution.orakllearn-catalog:8080
Catalog__Scopes__0=api://<CATALOG_API_CLIENT_ID>/access_as_user
```

> [!NOTE]
> `jbtievolution.orakllearn-catalog` is the Catalog service name provided by Docker Compose. For Visual Studio, use `https://localhost:33443` as the local `Catalog__BaseUrl`. For a non-Docker deployment, use `http://<CATALOG_INTERNAL_URL>` instead.

> [!NOTE]
> For the full settings, use the module pages listed at the top of this document instead of repeating them here.

## 6. Run Locally with Visual Studio

1. Open `JbtiEvolution.OraklLearn.sln` in Visual Studio.
2. Select the existing solution startup profile named `New Profile`. If it is not shown, configure **Multiple startup projects** with the five projects below set to **Start**.
3. Update the local `appsettings.secrets.json` files described in [Prepare Inputs and Secrets](#2-prepare-inputs-and-secrets), including `Catalog__BaseUrl=https://localhost:33443` in the Portal and Admin settings.
4. Start debugging with `F5`.

The multi-startup profile starts:

- `JbtiEvolution.OraklLearn.API`
- `JbtiEvolution.OraklLearn.Generator.Host`
- `JbtiEvolution.OraklLearn.AdminAPI`
- `JbtiEvolution.OraklLearn.Indexer`
- `JbtiEvolution.OraklLearn.Catalog`

Current local URLs defined in the solution:

| Service | HTTPS | HTTP |
|---|---|---|
| Portal API | `https://localhost:31443` | `http://localhost:31020` |
| Admin API | `https://localhost:32443` | `http://localhost:32001` |
| Catalog API | `https://localhost:33443` | `http://localhost:33080` |

> [!NOTE]
> Accept or trust the ASP.NET Core development certificate if Visual Studio prompts for it. The Entra redirect URIs must use the HTTPS URLs shown above.

## 7. Run with Docker Compose

The repository already contains a ready-to-use `docker-compose.yml`.

Before starting Docker Compose, complete the configuration in [Configure the Existing Application Settings](#5-configure-the-existing-application-settings). Docker Compose loads both `.containers-envs/*.env` and `.containers-envs-secrets/*.env` for every service.

Start the stack:

```bash
docker compose up --build
```

Detached mode:

```bash
docker compose up --build -d
```

Useful commands:

```bash
docker compose ps
docker compose logs -f jbtievolution.orakllearn-web-user
docker compose logs -f jbtievolution.orakllearn-web-admin
```

After the stack starts, open `http://localhost:9500` for the portal and `http://localhost:9501` for the admin interface. The current Compose file also maps Catalog to `http://localhost:9502`; use that only for internal diagnostics and do not publish it externally.

> [!WARNING]
> The included Dockerfiles use Windows base images. Do not run this stack in Linux container mode.

## 8. Publish Through the Entra Private Network Connector

For this solution, the simplest procedure is:

1. Run the application internally, either on a Windows host or with Docker Compose.
2. Publish only the portal through Microsoft Entra application proxy style access.
3. Keep Catalog, Generator, and Indexer internal.
4. Keep the admin site private unless external admin access is truly required.

### Internal targets

If you use the provided Docker Compose file on one host, the internal targets will usually be:

```text
http://<PORTAL_INTERNAL_URL>
http://<ADMIN_INTERNAL_URL>
```

Examples:

```text
http://orakllearn-host:9500
http://orakllearn-host:9501
```

### Portal publication

1. Install the Microsoft Entra connector on a server that can reach the internal application.
2. Create the portal enterprise application / publishing entry.
3. Set the internal URL to `http://<PORTAL_INTERNAL_URL>`.
4. Set the external URL to `https://<PORTAL_EXTERNAL_URL>`.
5. Enable Microsoft Entra ID pre-authentication.
6. Set `AzureAd__CallbackPath=https://<PORTAL_EXTERNAL_URL>/signin-oidc`.
7. Test the full login flow from outside the internal network.

### Admin publication

If external admin access is required:

1. Create a separate publishing entry for the admin site.
2. Set the internal URL to `http://<ADMIN_INTERNAL_URL>`.
3. Set the external URL to `https://<ADMIN_EXTERNAL_URL>`.
4. Restrict access to a dedicated admin group or equivalent policy.
5. Set `AzureAd__CallbackPath=https://<ADMIN_EXTERNAL_URL>/signin-oidc`.

### Best option for AdminAPI

The safest and simplest option is:

- keep `JbtiEvolution.OraklLearn.AdminAPI` private
- access it only from the internal network, VPN, or private connector policy

## 9. Build Docker Images

The repository already contains a helper script:

```powershell
.\build-docker-images.ps1 -Version <IMAGE_TAG>
```

It builds the images already used by the project:

- `jbtievolution/orakllearn.api:<IMAGE_TAG>`
- `jbtievolution/orakllearn.adminapi:<IMAGE_TAG>`
- `jbtievolution/orakllearn.generator:<IMAGE_TAG>`
- `jbtievolution/orakllearn.indexer:<IMAGE_TAG>`

If needed, build Catalog separately:

```bash
docker build -f JbtiEvolution.OraklLearn.Catalog/Dockerfile -t jbtievolution/orakllearn.catalog:<IMAGE_TAG> .
```

## 10. Validation Checklist

After configuration, verify:

- the portal starts locally
- the full Docker stack starts successfully
- Entra sign-in works for the portal
- the portal can call the Catalog API
- the admin site is either private or strongly restricted
- the connector can reach the internal target URLs
- background services remain internal-only

## 11. Summary

For this solution, the simplest deployment path is:

1. Build the existing solution.
2. Run it internally with Visual Studio or Docker Compose.
3. Configure three Entra app registrations: Portal, Admin, and Catalog.
4. Publish only the portal through the Entra private network / application proxy path.
5. Keep AdminAPI private if possible.

This approach stays aligned with the current project structure and avoids duplicating the detailed configuration already documented elsewhere in the wiki.
