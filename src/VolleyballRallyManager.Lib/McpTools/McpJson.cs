using System.Text.Json;
using System.Text.Json.Serialization;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Consistent JSON response envelope used by MCP tools.</summary>
public static class McpJson
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new SystemLocalDateTimeConverter());
        return options;
    }

    /// <summary>Serializes a successful result.</summary>
    public static string Success<T>(T data) => JsonSerializer.Serialize(new { success = true, data }, Options);

    /// <summary>Serializes a validation or lookup error.</summary>
    public static string Error(string message) => JsonSerializer.Serialize(new { success = false, error = message }, Options);

    private sealed class SystemLocalDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = DateTime.Parse(reader.GetString()!, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
            return value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Local) : value.ToLocalTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var local = value.Kind switch
            {
                DateTimeKind.Utc => value.ToLocalTime(),
                DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Local),
                _ => value
            };
            writer.WriteStringValue(local.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
