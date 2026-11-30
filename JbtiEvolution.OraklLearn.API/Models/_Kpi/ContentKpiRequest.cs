using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Swashbuckle.AspNetCore.Annotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ContentKpiRequest
    {
        [SwaggerSchema("User-defined specifications for content kpi analysis.")]
        [JsonPropertyName("settings")]
        public required ContentObjectiveSettings Settings { get; set; }

        [SwaggerSchema("The text provided by the user.")]
        [JsonPropertyName("content")]
        public required string Content { get; set; }

        [SwaggerSchema("The set of indicator catalogs to be utilized during the analysis.")]
        [JsonPropertyName("catalogs")]
        public required KpiCatalog[] Catalogs { get; set; }

        internal List<ValidationMessage> Valid(bool atLeastOne)
        {
            var errors = Settings.Valid(atLeastOne);

            if (Catalogs == null || Catalogs.Length == 0)
                errors.Add(new ValidationMessage(ApiCodes.ContentKpiAnalyserAtLeastOneCatalog,
                    Resources.ContentKpiAnalyserAtLeastOneCatalog));

            return errors;
        }
    }
}
