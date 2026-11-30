using JbtiEvolution.OraklLearn.Security.Middlewares;
using Microsoft.AspNetCore.Builder;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        => app.UseMiddleware<SecurityHeadersMiddleware>();
}
