using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class ConfigurationArtifactsWriterTests
{
    private const string CatalogClientId = "bee64320-ed4e-4db5-89e6-31ae3158d293";

    [Fact]
    public void Normalizes_legacy_bare_catalog_client_id_to_application_id_uri()
    {
        var audience = ConfigurationArtifactsWriter.NormalizeCatalogAudience(
            CatalogClientId,
            CatalogClientId);

        Assert.Equal($"api://{CatalogClientId}", audience);
    }

    [Fact]
    public void Preserves_catalog_application_id_uri()
    {
        var configuredAudience = $"api://{CatalogClientId}";

        var audience = ConfigurationArtifactsWriter.NormalizeCatalogAudience(
            CatalogClientId,
            configuredAudience);

        Assert.Equal(configuredAudience, audience);
    }

}
