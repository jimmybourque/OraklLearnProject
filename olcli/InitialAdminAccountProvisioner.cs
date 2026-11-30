using Azure;
using Azure.Core;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Net.Http.Headers;
using System.Text.Json;

namespace OraklLearnCli.Azure;

/// <summary>
/// Seeds exactly one OraklLearn administrator profile, but only for an empty
/// profile store. The Entra object ID is resolved from the supplied email so
/// the stored profile can be addressed by the authenticated application.
/// </summary>
internal sealed class InitialAdminAccountProvisioner
{
    private const string ProfileContainerName = "profile";
    private const string UserProfilePrefix = "user/";
    private static readonly string[] MicrosoftGraphScope = ["https://graph.microsoft.com/.default"];

    private readonly TokenCredential _credential;
    private readonly ProvisioningConsole _console;
    private readonly InitialAdministratorDefaults _defaults;

    public InitialAdminAccountProvisioner(
        TokenCredential credential,
        ProvisioningConsole console,
        InitialAdministratorDefaults defaults)
    {
        _credential = credential;
        _console = console;
        _defaults = defaults;
    }

    public async Task<InitialAdminAccountProvisioningResult> EnsureAsync(
        string storageAccountName,
        string storageKey,
        string tenantId,
        SavedUserInputs savedInputs)
    {
        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var container = serviceClient.GetBlobContainerClient(ProfileContainerName);

        if (await HasExistingUserProfileAsync(container))
        {
            _console.WriteWarning(
                "WARNING: Existing OraklLearn accounts were found. No initial administrator account will be created.");
            return new InitialAdminAccountProvisioningResult(
                InitialAdminAccountProvisioningStatus.IgnoredExistingAccount);
        }

        _console.WriteSection(
            "Initial administrator account",
            "No OraklLearn account exists yet. Provide the details for the first administrator.");
        var lastName = _console.ReadRequired("Administrator last name", savedInputs.AdminLastName);
        var firstName = _console.ReadRequired("Administrator first name", savedInputs.AdminFirstName);
        var email = _console.ReadRequired("Administrator user id (email)", savedInputs.AdminUserId);
        if (!IsEmailAddress(email))
        {
            throw new ArgumentException("Administrator email must be a valid email address.");
        }

        var credits = _console.ReadNonNegativeInteger(
            "Initial credits",
            defaultValue: savedInputs.AdminCredits ?? _defaults.Credits,
            comment: "Press ENTER to use the saved or configured initial-credit default.");

        if (!Guid.TryParse(tenantId, out var tenantGuid) || tenantGuid == Guid.Empty)
        {
            throw new InvalidOperationException("The selected Azure subscription does not provide a valid Microsoft Entra tenant ID.");
        }

        var objectId = await GetEntraObjectIdAsync(email);
        var blobName = $"{UserProfilePrefix}{tenantGuid:N}-{objectId:N}.json";
        var profile = new
        {
            tenantId = tenantGuid,
            objectId,
            isEnabled = true,
            events = Array.Empty<object>(),
            firstname = firstName,
            lastname = lastName,
            userId = email,
            collection = Array.Empty<object>(),
            finance = new { credits },
            creditsJustification = (string?)null,
        };
        var profileJson = JsonSerializer.Serialize(profile, new JsonSerializerOptions
        {
            WriteIndented = true,
        }) + Environment.NewLine;

        _console.WriteProgress($"Creating initial administrator account for '{email}'.");
        try
        {
            await container.GetBlobClient(blobName).UploadAsync(
                BinaryData.FromString(profileJson),
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "application/json" },
                    Metadata = new Dictionary<string, string> { ["username"] = email },
                });
            _console.WriteSuccess($"Initial administrator account '{email}' was created.");
            return new InitialAdminAccountProvisioningResult(
                InitialAdminAccountProvisioningStatus.Added,
                new InitialAdminAccount(firstName, lastName, email, credits));
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            _console.WriteWarning(
                "WARNING: An account was created concurrently. No initial administrator account was created by this run.");
            return new InitialAdminAccountProvisioningResult(
                InitialAdminAccountProvisioningStatus.IgnoredConcurrentCreation);
        }
    }

    private static async Task<bool> HasExistingUserProfileAsync(BlobContainerClient container)
    {
        await foreach (var _ in container.GetBlobsAsync(prefix: UserProfilePrefix))
        {
            return true;
        }

        return false;
    }

    private async Task<Guid> GetEntraObjectIdAsync(string email)
    {
        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(MicrosoftGraphScope),
            CancellationToken.None);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(email)}?$select=id");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        using var client = new HttpClient();
        using var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Unable to resolve '{email}' in Microsoft Entra ID (HTTP {(int)response.StatusCode}). " +
                "The account must exist and the Azure CLI identity needs permission to read directory users.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        var id = document.RootElement.GetProperty("id").GetString();
        if (!Guid.TryParse(id, out var objectId) || objectId == Guid.Empty)
        {
            throw new InvalidOperationException($"Microsoft Entra ID did not return a valid object ID for '{email}'.");
        }

        return objectId;
    }

    private static bool IsEmailAddress(string value)
    {
        try
        {
            return new System.Net.Mail.MailAddress(value).Address == value;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

internal enum InitialAdminAccountProvisioningStatus
{
    Added,
    IgnoredExistingAccount,
    IgnoredConcurrentCreation,
}

internal sealed record InitialAdminAccountProvisioningResult(
    InitialAdminAccountProvisioningStatus Status,
    InitialAdminAccount? Account = null);

internal sealed record InitialAdminAccount(
    string FirstName,
    string LastName,
    string UserId,
    int Credits);
