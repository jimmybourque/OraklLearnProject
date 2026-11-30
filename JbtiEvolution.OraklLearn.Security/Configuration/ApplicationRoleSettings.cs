namespace JbtiEvolution.OraklLearn.Security.Configuration;

/// <summary>
/// Selects the Entra app-role required by the application.
/// </summary>
public sealed class ApplicationRoleSettings
{
    public const string SectionName = "Security:Roles";

    /// <summary>
    /// The only supported values are 'user.all' for API or 'admin.all' for AdminAPI.
    /// </summary>
    public string DefaultRole { get; set; } = string.Empty;
}
