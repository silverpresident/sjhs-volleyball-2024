using System.Text.Json;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Consistent JSON response envelope used by MCP tools.</summary>
public static class McpJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializes a successful result.</summary>
    public static string Success<T>(T data) => JsonSerializer.Serialize(new { success = true, data }, Options);

    /// <summary>Serializes a validation or lookup error.</summary>
    public static string Error(string message) => JsonSerializer.Serialize(new { success = false, error = message }, Options);
}
