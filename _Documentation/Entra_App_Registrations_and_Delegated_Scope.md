# Microsoft Entra App Registrations and Delegated API Scope

## Overview

This page explains how to configure the Microsoft Entra app registrations required by `AIBookGenerator`.

The solution needs three app registrations:

| App registration | Purpose |
|---|---|
| Portal | Sign in end users in `JbtiEvolution.OraklLearn.API` |
| Admin | Sign in administrators in `JbtiEvolution.OraklLearn.AdminAPI` |
| Catalog API | Protect `JbtiEvolution.OraklLearn.Catalog` and expose a delegated scope |

This page also explains how to create a custom delegated API scope such as:

```text
api://<CATALOG_API_CLIENT_ID>/access_as_user
```

## Identity Model Used by This Solution

The sign-in flow is:

1. A user signs in to the Portal or Admin web application.
2. The web application receives an authentication result from Microsoft Entra ID.
3. The web application requests an access token for the Catalog API.
4. The Catalog API accepts the token only if it matches the expected audience and delegated scope configuration.

## Important Distinction: Scope vs Claim

`access_as_user` is not a custom claim by itself.

It is a custom **delegated scope name** that you define in the Catalog API app registration.

When a client application requests that scope successfully, the resulting access token usually contains:

- the standard `scp` claim
- the scope value `access_as_user` inside that `scp` claim

## Required App Registrations

Create these three app registrations in Microsoft Entra:

1. `AIBookGenerator-Portal`
2. `AIBookGenerator-Admin`
3. `AIBookGenerator-Catalog`

You may choose different display names, but keeping them distinct makes support easier.

## 1. Configure the Catalog API App Registration

The Catalog app registration is the most important one because it exposes the delegated scope consumed by the Portal and Admin applications.

### 1.1 Create the app registration

Create a new app registration for the Catalog API.

Suggested values:

| Setting | Value |
|---|---|
| Name | `AIBookGenerator-Catalog` |
| Supported account types | Your tenant choice |
| Redirect URI | Not required for basic API protection |

### 1.2 Set the Application ID URI

Open the Catalog app registration and go to **Expose an API**.

Set the **Application ID URI**. A common value is:

```text
api://<CATALOG_API_CLIENT_ID>
```

### 1.3 Create the custom delegated scope

Under **Expose an API**, add a scope.

Recommended values:

| Field | Value |
|---|---|
| Scope name | `access_as_user` |
| Who can consent | Admins and users, or admins only, according to your policy |
| Admin consent display name | `Access AIBookGenerator Catalog API` |
| Admin consent description | `Allows the application to access the AIBookGenerator Catalog API on behalf of the signed-in user.` |
| User consent display name | `Access AIBookGenerator Catalog API` |
| User consent description | `Allows the application to access the AIBookGenerator Catalog API on your behalf.` |
| State | Enabled |

The resulting delegated scope value will look like:

```text
api://<CATALOG_API_CLIENT_ID>/access_as_user
```

### 1.4 Optional: authorize known client applications

If you want to simplify consent management, add the Portal and Admin client application IDs under **Authorized client applications** after those apps exist.

### 1.5 Catalog application settings expected by the solution

The Catalog module expects Entra-related values such as:

```dotenv
AzureAd__Instance=https://login.microsoftonline.com/
AzureAd__Domain=<TENANT_DOMAIN>
AzureAd__TenantId=<TENANT_ID>
AzureAd__ClientId=<CATALOG_API_CLIENT_ID>
AzureAd__Audience=<CATALOG_API_CLIENT_ID>
AzureAd__Scope=api://<CATALOG_API_CLIENT_ID>/access_as_user
```

For the rest of the Catalog settings, use the existing wiki page:

- [Catalog](https://github.com/jimmybourque/OraklLearnProject/wiki/C.5.-Catalog-configuration)

## 2. Configure the Portal App Registration

The Portal app registration is used by `JbtiEvolution.OraklLearn.API`.

### 2.1 Create the app registration

Create a new app registration for the Portal web application.

Suggested values:

| Setting | Value |
|---|---|
| Name | `AIBookGenerator-Portal` |
| Platform | Web |
| Redirect URI for local development | `https://localhost:31443/signin-oidc` |
| Redirect URI for published portal | `https://<PORTAL_EXTERNAL_URL>/signin-oidc` |

### 2.2 Add logout URL if used

If you manage post-logout flow through the Entra registration, also add:

```text
https://<PORTAL_EXTERNAL_URL>/signout-callback-oidc
```

### 2.3 Create a client secret

Create a client secret for the Portal application.

Store it securely and use it in:

```dotenv
AzureAd__ClientSecret=<CLIENT_SECRET>
```

### 2.4 Add API permission to the Catalog delegated scope

Under **API permissions**:

1. Add a permission.
2. Choose **My APIs**.
3. Select the `AIBookGenerator-Catalog` application.
4. Choose **Delegated permissions**.
5. Select `access_as_user`.
6. Grant admin consent if your tenant policy requires it.

### 2.5 Portal application settings expected by the solution

Use values such as:

```dotenv
AzureAd__Instance=https://login.microsoftonline.com/
AzureAd__Domain=<TENANT_DOMAIN>
AzureAd__TenantId=<TENANT_ID>
AzureAd__ClientId=<PORTAL_CLIENT_ID>
AzureAd__ClientSecret=<PORTAL_CLIENT_SECRET>
AzureAd__CallbackPath=https://<PORTAL_EXTERNAL_URL>/signin-oidc
AzureAd__Audience=<PORTAL_CLIENT_ID>
Catalog__BaseUrl=http://<CATALOG_INTERNAL_URL>
Catalog__Scopes__0=api://<CATALOG_API_CLIENT_ID>/access_as_user
```

For the rest of the Portal settings, use the existing wiki page:

- [WebApi](https://github.com/jimmybourque/OraklLearnProject/wiki/C.1.-WebApi-configuration)

## 3. Configure the Admin App Registration

The Admin app registration is used by `JbtiEvolution.OraklLearn.AdminAPI`.

### 3.1 Create the app registration

Create a new app registration for the Admin web application.

Suggested values:

| Setting | Value |
|---|---|
| Name | `AIBookGenerator-Admin` |
| Platform | Web |
| Redirect URI for local development | `https://localhost:32443/signin-oidc` |
| Redirect URI for published admin site | `https://<ADMIN_EXTERNAL_URL>/signin-oidc` |

### 3.2 Add logout URL if used

If you manage post-logout flow through the Entra registration, also add:

```text
https://<ADMIN_EXTERNAL_URL>/signout-callback-oidc
```

### 3.3 Create a client secret

Create a client secret for the Admin application.

Store it securely and use it in:

```dotenv
AzureAd__ClientSecret=<CLIENT_SECRET>
```

### 3.4 Add API permission to the Catalog delegated scope

Under **API permissions**:

1. Add a permission.
2. Choose **My APIs**.
3. Select the `AIBookGenerator-Catalog` application.
4. Choose **Delegated permissions**.
5. Select `access_as_user`.
6. Grant admin consent if required.

### 3.5 Admin application settings expected by the solution

Use values such as:

```dotenv
AzureAd__Instance=https://login.microsoftonline.com/
AzureAd__Domain=<TENANT_DOMAIN>
AzureAd__TenantId=<TENANT_ID>
AzureAd__ClientId=<ADMIN_CLIENT_ID>
AzureAd__ClientSecret=<ADMIN_CLIENT_SECRET>
AzureAd__CallbackPath=https://<ADMIN_EXTERNAL_URL>/signin-oidc
AzureAd__Audience=<ADMIN_CLIENT_ID>
Catalog__BaseUrl=http://<CATALOG_INTERNAL_URL>
Catalog__Scopes__0=api://<CATALOG_API_CLIENT_ID>/access_as_user
AppSettings__LogoutRedirectUrl=https://<ADMIN_EXTERNAL_URL>/
```

> [!NOTE]
> Set `Catalog__BaseUrl` for the runtime model you use: `https://localhost:33443` for Visual Studio, `http://jbtievolution.orakllearn-catalog:8080` for the provided Docker Compose stack, or `http://<CATALOG_INTERNAL_URL>` for another internal deployment.

For the rest of the Admin settings, use the existing wiki page:

- [Admin](https://github.com/jimmybourque/OraklLearnProject/wiki/C.2.-AdminAPI-configuration)

## 4. Minimum Required Configuration Summary

This page configures identity only. A complete application run also requires the Azure Blob Storage, Azure Service Bus, and Generator inference settings documented by the linked module pages.

### Catalog API registration

- Create the app registration
- Set the Application ID URI
- Expose the delegated scope `access_as_user`
- Use the Catalog client ID as the API audience

### Portal registration

- Create a web app registration
- Add local and published redirect URIs
- Create a client secret
- Add delegated permission to the Catalog scope

### Admin registration

- Create a web app registration
- Add local and published redirect URIs
- Create a client secret
- Add delegated permission to the Catalog scope

## 5. Consent and Access Notes

- If users cannot consent in your tenant, an administrator must grant consent to the Catalog delegated scope for the Portal and Admin applications.
- If the Admin site is externally published, restrict access through user assignment, security groups, or Conditional Access.
- If the Admin site remains private, you may still keep its Entra app registration so authentication remains consistent.

## 6. Common Errors

### Redirect URI mismatch

Usually caused by:

- missing published redirect URI in the app registration
- wrong `AzureAd__CallbackPath`
- mismatch between proxy URL and configured public URL

### Successful sign-in but Catalog API access fails

Usually caused by:

- missing delegated API permission
- missing admin consent
- wrong `Catalog__Scopes__0` value
- wrong Catalog audience or API registration values

### Confusion between scope and claim

Remember:

- `access_as_user` = custom delegated scope name
- `scp` = standard token claim
- the access token typically contains `scp=access_as_user`

## 7. Official References

- App registration quickstart: [https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-register-app](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-register-app)
- Add a platform redirect URI: [https://learn.microsoft.com/en-us/entra/identity-platform/how-to-add-redirect-uri](https://learn.microsoft.com/en-us/entra/identity-platform/how-to-add-redirect-uri)
- Expose an API and add scopes: [https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-expose-web-apis](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-expose-web-apis)
- Request delegated permissions to an API: [https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-access-web-apis](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-access-web-apis)
- Microsoft identity platform overview: [https://learn.microsoft.com/en-us/entra/identity-platform/](https://learn.microsoft.com/en-us/entra/identity-platform/)
