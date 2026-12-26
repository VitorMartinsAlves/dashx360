using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DashX360.Linux.Core;

public static class Jsons
{
    public static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        var o = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = null,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
        o.Converters.Add(new JsonStringEnumConverter());
        o.Converters.Add(new PlaytimeConverter());
        return o;
    }

    private sealed class PlaytimeConverter : JsonConverter<TimeSpan>
    {
        public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String) throw new JsonException("Expected a playtime string.");
            string value = reader.GetString()!;
            if (TimeSpan.TryParseExact(value, "c", CultureInfo.InvariantCulture, out var time)) return time;

            // Older seed data encodes elapsed hours directly, even beyond one day.
            int colon = value.IndexOf(':');
            if (colon > 0 &&
                int.TryParse(value.AsSpan(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out int hours) &&
                TimeSpan.TryParseExact("00" + value[colon..], "c", CultureInfo.InvariantCulture, out var remainder))
                return TimeSpan.FromHours(hours) + remainder;
            throw new JsonException($"Invalid playtime: {value}");
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString("c", CultureInfo.InvariantCulture));
    }

    public static T? ReadFile<T>(string path) where T : class
    {
        try
        {
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Read {path}", ex);
            try { File.Copy(path, path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true); } catch { }
            return null;
        }
    }

    public static bool WriteFile<T>(string path, T value)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
            File.Move(tmp, path, true);
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Write {path}", ex);
            return false;
        }
    }
}
