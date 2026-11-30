using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Catalog.Dto.Models;

public sealed class CatalogSearchItem
{
    public string Kind { get; init; } = "";
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public object? Value { get; init; }
    public string[] MatchReasons { get; init; } = [];
}

public sealed class CatalogFacet
{
    public string Value { get; init; } = "";
    public int Count { get; init; }
}

public sealed class CatalogSearchResponse
{
    public CatalogSearchItem[] Items { get; init; } = [];
    public string? NextCursor { get; init; }
    public int ApproximateTotal { get; init; }
    public Dictionary<string, CatalogFacet[]> Facets { get; init; } = [];
    public CatalogSearchRequest AppliedQuery { get; init; } = new();
}

