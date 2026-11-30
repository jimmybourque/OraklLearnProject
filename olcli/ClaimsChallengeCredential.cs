using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.Core;
using Azure.Identity;

namespace OraklLearnCli.Azure;

/// <summary>
/// Starts with the Azure CLI credential, then switches to an interactive
/// browser credential only if Conditional Access returns a claims challenge.
/// AzureCliCredential intentionally does not support claims challenges.
/// </summary>
internal sealed class ClaimsChallengeCredential : TokenCredential
{
    // AzureCliCredential cannot answer Conditional Access claims challenges. Keep the
    // interactive response in the OS-protected MSAL cache so a new `ol` process can
    // satisfy the same challenge without opening the browser again.
    private const string PersistentCacheName = "OraklLearn.Cli.ClaimsChallenge";

    private readonly TokenCredential _azureCliCredential;
    private readonly string? _tenantId;
    private readonly Action _onClaimsChallenge;
    private readonly Func<string, TokenCredential> _interactiveCredentialFactory;
    private readonly SemaphoreSlim _claimsCredentialLock = new(1, 1);
    private TokenCredential? _claimsCredential;
    private string? _claimsChallenge;

    public ClaimsChallengeCredential(
        TokenCredential azureCliCredential,
        string? tenantId,
        Action onClaimsChallenge,
        Func<string, TokenCredential>? interactiveCredentialFactory = null)
    {
        _azureCliCredential = azureCliCredential;
        _tenantId = tenantId;
        _onClaimsChallenge = onClaimsChallenge;
        _interactiveCredentialFactory = interactiveCredentialFactory ?? CreateInteractiveBrowserCredential;
    }

    public override AccessToken GetToken(
        TokenRequestContext requestContext,
        CancellationToken cancellationToken)
    {
        return GetTokenAsync(requestContext, cancellationToken).AsTask().GetAwaiter().GetResult();
    }

    public override async ValueTask<AccessToken> GetTokenAsync(
        TokenRequestContext requestContext,
        CancellationToken cancellationToken)
    {
        if (_claimsCredential is not null)
        {
            return await _claimsCredential.GetTokenAsync(
                AddClaims(requestContext, _claimsChallenge!),
                cancellationToken);
        }

        try
        {
            return await _azureCliCredential.GetTokenAsync(requestContext, cancellationToken);
        }
        catch (AuthenticationFailedException exception) when (
            ClaimsChallengeParser.TryParse(exception.Message, out var challengeTenantId, out var claimsChallenge))
        {
            var signInTenantId = _tenantId ?? challengeTenantId;
            if (string.IsNullOrWhiteSpace(signInTenantId))
            {
                throw new InvalidOperationException(
                    "Azure requires additional authentication claims, but the affected tenant could not be identified.",
                    exception);
            }

            await _claimsCredentialLock.WaitAsync(cancellationToken);
            try
            {
                if (_claimsCredential is not null)
                {
                    return await _claimsCredential.GetTokenAsync(
                        AddClaims(requestContext, _claimsChallenge!),
                        cancellationToken);
                }

                _onClaimsChallenge();
                var interactiveCredential = _interactiveCredentialFactory(signInTenantId);
                var token = await interactiveCredential.GetTokenAsync(
                    AddClaims(requestContext, claimsChallenge),
                    cancellationToken);
                _claimsChallenge = claimsChallenge;
                _claimsCredential = interactiveCredential;
                return token;
            }
            finally
            {
                _claimsCredentialLock.Release();
            }
        }
    }

    private static TokenCredential CreateInteractiveBrowserCredential(string tenantId) =>
        new InteractiveBrowserCredential(new InteractiveBrowserCredentialOptions
        {
            TenantId = tenantId,
            TokenCachePersistenceOptions = new TokenCachePersistenceOptions
            {
                Name = PersistentCacheName,
            },
        });

    private static TokenRequestContext AddClaims(TokenRequestContext requestContext, string claimsChallenge) =>
        new(
            requestContext.Scopes,
            requestContext.ParentRequestId,
            claimsChallenge,
            requestContext.TenantId,
            requestContext.IsCaeEnabled);
}

internal static class ClaimsChallengeParser
{
    public static bool TryParse(
        string message,
        out string? tenantId,
        out string claimsChallenge)
    {
        tenantId = null;
        claimsChallenge = string.Empty;

        var claimsOptionIndex = message.IndexOf("--claims-challenge", StringComparison.OrdinalIgnoreCase);
        if (claimsOptionIndex < 0)
        {
            return false;
        }

        var jsonStartIndex = message.IndexOf('{', claimsOptionIndex);
        if (jsonStartIndex < 0 || !TryReadJsonObject(message, jsonStartIndex, out claimsChallenge))
        {
            return false;
        }

        try
        {
            using var _ = JsonDocument.Parse(claimsChallenge);
        }
        catch (JsonException)
        {
            return false;
        }

        var tenantMatch = Regex.Match(
            message,
            "--tenant\\s+(?<tenant>[^\\s'\\\"]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        tenantId = tenantMatch.Success ? tenantMatch.Groups["tenant"].Value : null;
        return true;
    }

    private static bool TryReadJsonObject(string value, int startIndex, out string jsonObject)
    {
        var depth = 0;
        var inString = false;
        var isEscaped = false;

        for (var index = startIndex; index < value.Length; index++)
        {
            var character = value[index];
            if (inString)
            {
                if (isEscaped)
                {
                    isEscaped = false;
                }
                else if (character == '\\')
                {
                    isEscaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (character == '"')
            {
                inString = true;
            }
            else if (character == '{')
            {
                depth++;
            }
            else if (character == '}' && --depth == 0)
            {
                jsonObject = value[startIndex..(index + 1)];
                return true;
            }
        }

        jsonObject = string.Empty;
        return false;
    }
}
