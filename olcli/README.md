# ol

`ol` provisions the Azure infrastructure required by OraklLearn and writes a
complete configuration bundle for every runtime module.

Run it from the repository root:

```powershell
dotnet run --project olcli
```

Display the command-line help in English with `-h` or `--help`:

```powershell
dotnet run --project olcli -- --help
```

The only accepted command-line options are `-silent`, `-artifacts <folder>`
(or `-artifacts=<folder>`), and `-h`/`--help`. An invalid option displays the
help text and exits with an error.

Use `-silent` to accept every available saved or computed default automatically.
Values without a default, including secrets, remain interactive:

```powershell
dotnet run --project olcli -- -silent -artifacts test1
```

The `-artifacts <folder>` option is required with `-silent`; it identifies the
folder containing the persisted values and receiving the generated secret
files. Without `-silent`, the artifacts folder remains interactive.

The tool checks the current Azure CLI session. If no session is present, it runs
`az login` and waits for the browser sign-in to complete. Resource management is
then performed through the Azure .NET management SDK and Microsoft Graph, not
through Azure CLI commands.

If a tenant requires MFA or an Azure claims challenge while obtaining a
management token, the tool opens a Microsoft Entra browser sign-in for the
affected tenant with the requested claims. Complete that sign-in and the
provisioning session will continue.

After sign-in, it uses the tenant of the active Azure CLI account and lists only
the enabled subscriptions in that tenant. Select the numbered subscription where
the resources should be deployed; the tool uses its subscription ID and tenant
automatically.

## Azure resources

The tool creates missing resources and reuses existing ones without changing
their unrelated settings:

- Resource group in the selected region.
- Storage account (StorageV2, Standard LRS) and these private Blob containers:
  `profile`, `catalog`, `transaction-tracing`, `exam-revision-project`,
  `exam-editor-caching`, `book-editor-caching`, `transaction-working`, and
  `indexer`, and `mutex`. It also creates `profile/system/default-cost.json` with the
  standard cost profile when that blob does not already exist.
- When the `profile` container has no user account, the tool prompts for the
  first administrator's name, email, and initial credits (zero by default).
  It resolves the email in Microsoft Entra ID before creating the profile. If
  an account already exists, it does not prompt and displays a highlighted
  warning that no administrator account is created.
- Service Bus namespace (Basic) and the `slow`, `moderated`, `fast`, and
  `indexing` queues.
- Queue-scoped SAS policies with least privilege:
  - Admin API: `Send` to `indexing`.
  - User API: `Send` to all four queues.
  - Generator: `Listen` to `slow`, `moderated`, and `fast`.
  - Indexer: `Listen` to `indexing`.
- A Log Analytics workspace and a workspace-based Application Insights resource.
  OL CLI enforces 30 days of data retention and a 100% Application Insights
  sampling percentage, including when it reuses existing resources.
- A shared **OraklLearn Operations Dashboard** Workbook connected to Application
  Insights. It lists applications by their latest heartbeat,
  processor executions over time, processor execution distribution, and the
  top 20 API users. Every OraklLearn host emits the low-volume
  <c>orakllearn.instance.heartbeat</c> metric once a minute. The dashboard has
  a stable Azure resource ID: a later `ol` run reuses it when unchanged and
  updates it when the bundled definition changes. Its KQL queries are
  maintained as individual text resources in `resources/operations-workbook/`,
  copied next to the `ol` executable, and loaded at provisioning time. The
  Workbook remains associated with the Application Insights component
  provisioned by `ol`; its queries run against the linked Log Analytics
  workspace provisioned by that same run.

Before provisioning, the tool verifies and, when necessary, registers these
Azure resource providers in the selected subscription: `Microsoft.Resources`,
`Microsoft.Storage`, `Microsoft.ServiceBus`, `Microsoft.OperationalInsights`,
and `Microsoft.Insights`.

The Application Insights name is `<service-bus-name>-insights`; the Log Analytics
workspace name is `<service-bus-name>-logs`.

## Microsoft Entra ID applications

Before changing Azure resources, the tool asks for the OraklLearn app-registration
name prefix, then automatically reuses the two matching
registrations when both exist. When neither exists, the tool asks the operator
to confirm the required Microsoft Entra roles before initializing two
single-tenant registrations:
`<prefix>-ORAKLLEARN-FRONTEND` for the User and Admin portals, and `<prefix>-ORAKLLEARN-CATALOG` for
the Catalog API. Both expose `api://<client-id>` and a `user_access` delegated
scope. `<prefix>-ORAKLLEARN-FRONTEND` defines the `user.all` and `admin.all` app roles, and
receives delegated `user_access` access to `<prefix>-ORAKLLEARN-CATALOG` for the
on-behalf-of flow.

Initialization creates and persists the `<prefix>-ORAKLLEARN-FRONTEND` client secret. On a
reuse run, the tool validates the tracked secret against Microsoft Entra ID and
its expiry. It creates and persists a replacement secret when the tracked secret
is missing, invalid, no longer exists, or expires within the next 90 days. The
previous secret is retained until its own expiry to avoid interrupting an active
deployment, then removed automatically on a later run. On every run,
the tool ensures that both registrations have a tenant-local service principal;
these objects appear as the corresponding Enterprise applications in Entra ID.
On every run,
the tool verifies that the Frontend registration authorizes the generated User
and Admin OpenID Connect callback URIs, adding only any URI that is missing. If
exactly one matching registration exists, provisioning stops rather than
changing a partial configuration. On every run, the initial administrator's
Microsoft Entra user principal name (UPN), either saved in
`.artifacts-inputs.json` or entered by the operator, is resolved in Entra ID
and added as an owner of both OraklLearn registrations and their corresponding
Enterprise applications. That user is also assigned the `admin.all` app role in
the Frontend Enterprise application, along with the `user.all` role so the
administrator can use both portals. The operation is idempotent.
The signed-in Azure CLI
user needs Microsoft Entra `Application Administrator` or `Cloud Application
Administrator`; these roles also allow tenant-wide consent for this OraklLearn
delegated scope. A `Privileged Role Administrator` or `Global Administrator`
also has the necessary consent authority.

## Configuration artifacts

The requested subdirectory is created under `.generated-config` in the current
working directory. This parent directory is ignored by Git because it contains
generated configuration and secrets.
Re-running the tool with the same subdirectory updates its generated files,
while leaving unrelated files in that directory untouched. The tool copies the
non-secret environment file, then generates a secret environment file and an
`appsettings.secrets.json` file for each runtime in the same module directory:

- `admin/admin.env`, `admin/admin_secrets.env`, and `admin/appsettings.secrets.json`
- `user/user.env`, `user/user_secrets.env`, and `user/appsettings.secrets.json`
- `generator/generator.env`, `generator/generator_secrets.env`, and `generator/appsettings.secrets.json`
- `indexer/indexer.env`, `indexer/indexer_secrets.env`, and `indexer/appsettings.secrets.json`
- `catalog/catalog.env`, `catalog/catalog_secrets.env`, and `catalog/appsettings.secrets.json`

The Admin module's generated `admin_secrets.env` and `appsettings.secrets.json` also contain
`ApplicationInsights:WorkspaceId`. It is the Log Analytics Workspace ID linked to Application
Insights and is required only by the Admin API to read dashboard statistics. The User Portal does
not receive this value because it only emits telemetry.

The tool also writes `docker-compose.yml` at the artifacts root. It references
the copied and generated environment files using paths relative to that
directory (for example, `./user/user.env`). Its build contexts point back to
the repository root with a relative path, so it can be used directly from the
artifacts directory.

After provisioning, the final summary displays commands for building, deploying,
or doing both in one step:

```powershell
docker compose -f "<artifacts-directory>\docker-compose.yml" build
docker compose -f "<artifacts-directory>\docker-compose.yml" down --remove-orphans
docker compose -f "<artifacts-directory>\docker-compose.yml" up --detach
docker compose -f "<artifacts-directory>\docker-compose.yml" up --build --detach
```

At the beginning of an interactive run, the tool asks whether to generate new
configuration artifacts, build Docker images, and deploy the services. The
three prompts are independent and each defaults to `y`; enter `n` to skip the
corresponding action. If artifact generation is skipped, a selected build or
deployment uses the existing `docker-compose.yml` in the artifacts directory.
In that Docker-only path, Azure authentication and provisioning are skipped.
If image building is skipped, deployment uses existing images. If both Docker
actions are skipped, the tool exits immediately. These choices are always
displayed, including when `-silent` is used; only the provisioning-value prompts
are skipped by silent mode. Before an
approved deployment, it runs `docker compose down --remove-orphans` for the
generated Compose file to remove existing containers from that same deployment.
Named volumes are retained.

The cleanup runs even when no containers are listed, so that a partially
created Compose network is removed before deployment. If Windows HNS still
reports a network conflict such as `object already exists`, the tool explains
the issue, asks the operator to restart Docker Desktop manually, waits for the
Windows engine, and retries the Compose start once. It never runs a global
Docker network prune or invokes `docker desktop restart` itself. If Docker is
ready but has switched to Linux containers, it fails immediately with that
specific instruction rather than waiting for the full timeout.

The HNS recovery applies whether the failure occurred while removing a prior
Compose deployment or creating the new one. Before declaring success, the tool
checks every declared Compose service: it must be running and, when it has a
healthcheck, healthy. It retries an HNS recovery only once; a repeated HNS error
is reported with the exact Docker error and does not trigger a destructive
machine-wide Docker network cleanup.

After a successful deployment, `ol` smoke-tests the User and Admin
portal URLs for up to two minutes. Both URLs must return a successful or
redirect response before the tool opens them in the default browser. A normal
deployment does not restart Docker Desktop.

Before a build, the tool verifies `docker info --format {{.OSType}}`. If Docker
is already using Windows containers, it logs that the engine is ready. If it is
using Linux containers, the tool asks for confirmation before running
`docker desktop engine use windows`, then waits for Docker Desktop to report
the Windows engine before starting the build.

The corresponding templates in `olcli/templates-containers-envs-secrets/` are the source of
truth for the required key set and ordering. Generation stops with a clear
error if the tool has no value for any required template key.

The environment files contain Docker values, including the Catalog container
endpoint and public reverse-proxy URLs. The JSON files retain the local Visual
Studio defaults used by the projects, such as `http://localhost:33080/` for the
Catalog API and the local portal callback and redirect paths.

## Configurable defaults

`appsettings.json`, distributed beside the `ol` executable, is the
single source for generated-configuration defaults. It contains:

- `RuntimeConfiguration`: Docker URLs, public URL templates, callback URL
  templates, the Entra instance, and non-secret prompt defaults.
- `LocalJsonConfiguration`: the Visual Studio URL, callback-path, and redirect
  overrides written to `appsettings.secrets.json`.
- `InitialAdministrator`: the initial-credit default.

Update this file to adapt the generated values for another local or deployed
environment; no source-code change is required. The tool validates that every
required setting is present when it starts.

## Saved prompt values

The tool saves entered values, including secrets, to `.artifacts-inputs.json`
inside the selected artifacts subdirectory. It also records the currently read
Storage `key1` and Service Bus queue-policy connection strings, replacing a
saved value only when Azure returns a different one. A later run offers those
values as defaults instead of the system defaults. Protect this file because it
contains credentials.

The tool asks only for information Azure cannot derive or provision: public URLs,
Microsoft Entra application registration values, separate User-site and
Admin-site CORS origins, logo URL, and the
OpenAI key. Their order follows the global configuration flow in `ol`.
The public-domain value selects the defaults for portal URLs and CORS origins:
any public domain uses reverse-proxy URLs, while `localhost` uses direct local
URLs and ports. Leave the public-domain prompt blank to select `localhost`
automatically.

## Required permissions

The Azure CLI account must have the `Owner` role on the target subscription
before provisioning begins. This grants the required ability to create or read
the listed resources, retrieve Storage and Service Bus access keys, and register
resource providers. Organizational policies may require additional roles. The
tool deliberately does not create Microsoft Entra application registrations or
OpenAI API keys.
