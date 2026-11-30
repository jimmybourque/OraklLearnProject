namespace JbtiEvolution.OraklLearn.AdminAPI.Models;

/// <summary>
/// Explicit confirmation required before permanently deleting an 
/// account and its owned content.
/// </summary>
public sealed class DeleteUserProfileRequest
{
    public bool Acknowledged { get; set; }
}
