using Azure.Core;
using Azure.Identity;
using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class ClaimsChallengeCredentialTests
{
    private const string TenantId = "ee80dd26-156d-4352-a76b-effb30e9df41";
    private const string ClaimsChallenge = "{\"access_token\":{\"acrs\":{\"essential\":true,\"values\":[\"p1\"]}}}";
    private const string ChallengeMessage =
        "Azure CLI authentication requires multi-factor authentication or additional claims. " +
        "Please run 'az login --tenant " + TenantId + " --claims-challenge " + ClaimsChallenge + "' to re-authenticate.";

    [Fact]
    public async Task Switches_to_interactive_credential_with_the_required_claims()
    {
        var primaryCredential = new ClaimsChallengeThrowingCredential(ChallengeMessage);
        var interactiveCredential = new RecordingCredential();
        var notificationCount = 0;
        string? requestedTenantId = null;
        var credential = new ClaimsChallengeCredential(
            primaryCredential,
            TenantId,
            () => notificationCount++,
            tenantId =>
            {
                requestedTenantId = tenantId;
                return interactiveCredential;
            });

        var request = new TokenRequestContext(["https://management.azure.com/.default"]);

        var firstToken = await credential.GetTokenAsync(request, CancellationToken.None);
        var secondToken = await credential.GetTokenAsync(request, CancellationToken.None);

        Assert.Equal("claims-token", firstToken.Token);
        Assert.Equal("claims-token", secondToken.Token);
        Assert.Equal(1, primaryCredential.CallCount);
        Assert.Equal(2, interactiveCredential.CallCount);
        Assert.Equal(1, notificationCount);
        Assert.Equal(TenantId, requestedTenantId);
        Assert.All(interactiveCredential.RequestContexts, context => Assert.Equal(ClaimsChallenge, context.Claims));
    }

    [Fact]
    public void Parses_tenant_and_nested_json_claims_from_the_azure_cli_message()
    {
        var parsed = ClaimsChallengeParser.TryParse(
            ChallengeMessage,
            out var tenantId,
            out var claimsChallenge);

        Assert.True(parsed);
        Assert.Equal(TenantId, tenantId);
        Assert.Equal(ClaimsChallenge, claimsChallenge);
    }

    [Fact]
    public void Does_not_parse_unrelated_authentication_errors()
    {
        var parsed = ClaimsChallengeParser.TryParse(
            "Azure CLI authentication failed. Please run az login.",
            out var tenantId,
            out var claimsChallenge);

        Assert.False(parsed);
        Assert.Null(tenantId);
        Assert.Equal(string.Empty, claimsChallenge);
    }

    [Fact]
    public async Task Uses_azure_cli_credential_without_opening_a_browser_when_no_challenge_is_returned()
    {
        var primaryCredential = new RecordingCredential();
        var interactiveCredentialCreated = false;
        var credential = new ClaimsChallengeCredential(
            primaryCredential,
            TenantId,
            () => throw new InvalidOperationException("A normal Azure CLI token request must not open a browser."),
            _ =>
            {
                interactiveCredentialCreated = true;
                return new RecordingCredential();
            });

        var token = await credential.GetTokenAsync(
            new TokenRequestContext(["https://management.azure.com/.default"]),
            CancellationToken.None);

        Assert.Equal("claims-token", token.Token);
        Assert.Equal(1, primaryCredential.CallCount);
        Assert.False(interactiveCredentialCreated);
        Assert.Null(primaryCredential.RequestContexts.Single().Claims);
    }

    private sealed class ClaimsChallengeThrowingCredential(string message) : TokenCredential
    {
        public int CallCount { get; private set; }

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            throw new AuthenticationFailedException(message);

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken)
        {
            CallCount++;
            throw new AuthenticationFailedException(message);
        }
    }

    private sealed class RecordingCredential : TokenCredential
    {
        public int CallCount { get; private set; }
        public List<TokenRequestContext> RequestContexts { get; } = [];

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            GetTokenAsync(requestContext, cancellationToken).AsTask().GetAwaiter().GetResult();

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken)
        {
            CallCount++;
            RequestContexts.Add(requestContext);
            return ValueTask.FromResult(new AccessToken("claims-token", DateTimeOffset.UtcNow.AddHours(1)));
        }
    }
}
