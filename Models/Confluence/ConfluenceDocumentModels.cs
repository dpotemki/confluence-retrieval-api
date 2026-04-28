using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConfluenceRetrievalApi.Models.Confluence;

public sealed class ConfluenceDocument
{
    [JsonPropertyName("results")]
    public IReadOnlyList<ConfluencePage> Results { get; init; } = [];

    [JsonPropertyName("start")]
    public int Start { get; init; }

    [JsonPropertyName("limit")]
    public int Limit { get; init; }

    [JsonPropertyName("size")]
    public int Size { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string> Links { get; init; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluencePage
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("space")]
    public ConfluenceSpace? Space { get; init; }

    [JsonPropertyName("history")]
    public ConfluenceHistory? History { get; init; }

    [JsonPropertyName("version")]
    public ConfluenceVersion? Version { get; init; }

    [JsonPropertyName("ancestors")]
    public IReadOnlyList<ConfluenceAncestor> Ancestors { get; init; } = [];

    [JsonPropertyName("body")]
    public ConfluenceBody? Body { get; init; }

    [JsonPropertyName("extensions")]
    public Dictionary<string, JsonElement>? Extensions { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string> Links { get; init; } = new();

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceSpace
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("key")]
    public string Key { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("_links")]
    public Dictionary<string, string>? Links { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceHistory
{
    [JsonPropertyName("latest")]
    public bool Latest { get; init; }

    [JsonPropertyName("createdBy")]
    public ConfluenceUser? CreatedBy { get; init; }

    [JsonPropertyName("createdDate")]
    public string? CreatedDate { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string>? Links { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceVersion
{
    [JsonPropertyName("by")]
    public ConfluenceUser? By { get; init; }

    [JsonPropertyName("when")]
    public string? When { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("number")]
    public int Number { get; init; }

    [JsonPropertyName("minorEdit")]
    public bool MinorEdit { get; init; }

    [JsonPropertyName("hidden")]
    public bool Hidden { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string>? Links { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceAncestor
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("extensions")]
    public Dictionary<string, JsonElement>? Extensions { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string>? Links { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceBody
{
    [JsonPropertyName("storage")]
    public ConfluenceStorageBody? Storage { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceStorageBody
{
    [JsonPropertyName("value")]
    public string Value { get; init; } = string.Empty;

    [JsonPropertyName("representation")]
    public string Representation { get; init; } = string.Empty;

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceUser
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("userKey")]
    public string? UserKey { get; init; }

    [JsonPropertyName("profilePicture")]
    public ConfluenceProfilePicture? ProfilePicture { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("_links")]
    public Dictionary<string, string>? Links { get; init; }

    [JsonPropertyName("_expandable")]
    public Dictionary<string, string>? Expandable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}

public sealed class ConfluenceProfilePicture
{
    [JsonPropertyName("path")]
    public string Path { get; init; } = string.Empty;

    [JsonPropertyName("width")]
    public int Width { get; init; }

    [JsonPropertyName("height")]
    public int Height { get; init; }

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; init; }
}
