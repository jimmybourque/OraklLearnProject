using JbtiEvolution.OraklLearn.Diagnostics.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Configuration;

namespace JbtiEvolution.OraklLearn.Diagnostics.Middlewares;

/// <summary>
/// Records each call to the user-facing API as an activity event.
/// </summary>
/// <remarks>
/// The metric deliberately contains no user identifier: Application Insights metric dimensions must remain
/// low-cardinality and must not contain personal data. The request total per time interval is the activity rate.
/// </remarks>
public sealed class UserActivityMetricsMiddleware(RequestDelegate next)
{
    private const string UserApiActivityEvent = "orakllearn.user.activity.api_request";

    /// <summary>
    /// Records every MVC controller endpoint after the rest of the request pipeline
    /// completes, including anonymous endpoints and authorization rejections.
    /// </summary>
    public async Task InvokeAsync(
        HttpContext context,
        IApplicationInsightsDiagnostics diagnostics,
        IConfiguration configuration)
    {
        var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (action is null)
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        finally
        {
            string? userIdClaim = configuration["OpenId:UserIdentityIdClaim"];
            string? userNameClaim = configuration["OpenId:UserDisplayNameClaim"];

            string? userId = GetClaimValue(context, userIdClaim);
            string? displayName = GetClaimValue(context, userNameClaim);

            var metricDimensions = new Dictionary<string, string>
            {
                [DiagnosticsDimensionNames.HttpMethod] = context.Request.Method
            };

            diagnostics.TrackCounter(DiagnosticsMetricNames.UserApiRequests, dimensions: metricDimensions);

            var eventProperties = new Dictionary<string, string>(metricDimensions);

            AddEventProperty(eventProperties, DiagnosticsDimensionNames.UserName, userId);
            AddEventProperty(eventProperties, DiagnosticsDimensionNames.UserDisplayName, displayName);
            eventProperties["api.controller"] = action.ControllerName;
            eventProperties["api.action"] = action.ActionName;
            eventProperties["http.status_code"] = context.Response.StatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
            eventProperties["user.authentication"] = context.User.Identity?.IsAuthenticated == true
                ? "authenticated"
                : "anonymous";

            diagnostics.TrackEvent(UserApiActivityEvent, eventProperties, userId);
        }
    }

    private static string? GetClaimValue(HttpContext context, string? claimType) =>
        context.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(claimType)
            ? context.User.FindFirst(claimType)?.Value
            : null;

    private static void AddEventProperty(IDictionary<string, string> properties, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            properties[name] = value;
        }
    }
}
