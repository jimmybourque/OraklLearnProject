using JbtiEvolution.OraklLearn.Types;

namespace JbtiEvolution.OraklLearn.Core;

/// <summary>
/// Immutable Entra identity used to address a user profile in blob storage.
/// The display name is intentionally excluded because it can be renamed and is
/// not a security principal identifier.
/// </summary>
public readonly record struct ProfileIdentity(Guid TenantId, Guid ObjectId)
{
    public string StorageId => $"{ObjectExtensions.ProfileStorage_UserPrefix}/{TenantId:N}-{ObjectId:N}.json";

    public string StorageKey => $"{TenantId:N}-{ObjectId:N}";

    public static bool TryCreate(string? tenantId, string? objectId, out ProfileIdentity identity)
    {
        if (Guid.TryParse(tenantId, out Guid tenant) && tenant != Guid.Empty &&
            Guid.TryParse(objectId, out Guid objectIdentifier) && objectIdentifier != Guid.Empty)
        {
            identity = new ProfileIdentity(tenant, objectIdentifier);
            return true;
        }

        identity = default;
        return false;
    }

    public static bool TryParseStorageKey(string? value, out ProfileIdentity identity)
    {
        string[] parts = value?.Split('-', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (parts.Length == 2)
            return TryCreate(parts[0], parts[1], out identity);

        identity = default;
        return false;
    }
}
