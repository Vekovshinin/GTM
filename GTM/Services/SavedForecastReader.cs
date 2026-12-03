using System.Globalization;
using System.Text.Json;
using GTM.ViewModels;

namespace GTM.Services
{
    public static class SavedForecastReader
    {
        public static SavedRateForecast? Read(string? resultJson, string parameterKey, DateTime createdAt)
        {
            if (string.IsNullOrWhiteSpace(resultJson))
                return null;
            try
            {
                using var doc = JsonDocument.Parse(resultJson);
                var root = doc.RootElement;
                if (!TryGet(root, "forecasts", out var forecasts))
                    forecasts = default;
                JsonElement bundle = default;
                var found = forecasts.ValueKind == JsonValueKind.Object && TryGet(forecasts, parameterKey, out bundle);
                if (!found && TryGet(root, "forecast", out var single))
                {
                    bundle = single;
                    found = bundle.ValueKind == JsonValueKind.Object;
                }

                if (!found || !TryGet(bundle, "points", out var points) || points.ValueKind != JsonValueKind.Array || points.GetArrayLength() == 0)
                    return null;

                var best = TryGet(bundle, "bestKey", out var bestEl) && bestEl.ValueKind == JsonValueKind.String
                    ? bestEl.GetString() ?? ""
                    : "";
                var labels = new List<string>();
                var fact = new List<double?>();
                var rate = new List<double?>();
                foreach (var point in points.EnumerateArray())
                {
                    if (!TryGet(point, "date", out var dateEl))
                        continue;
                    var date = dateEl.ValueKind == JsonValueKind.String && DateTime.TryParse(dateEl.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
                        ? parsed
                        : dateEl.GetDateTime();
                    labels.Add(date.ToString("dd.MM.yyyy"));
                    var isForecast = TryGet(point, "isForecast", out var flagEl) && flagEl.ValueKind == JsonValueKind.True;
                    fact.Add(isForecast ? null : ReadNullable(point, "fact"));
                    rate.Add(ReadMethod(point, best));
                }

                if (labels.Count == 0 || rate.All(item => item == null))
                    return null;

                var method = best;
                if (TryGet(bundle, "methods", out var methods) && methods.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in methods.EnumerateArray())
                    {
                        var key = TryGet(item, "key", out var keyEl) ? keyEl.GetString() : null;
                        if (string.Equals(key, best, StringComparison.OrdinalIgnoreCase) && TryGet(item, "title", out var titleEl))
                        {
                            method = titleEl.GetString() ?? best;
                            break;
                        }
                    }
                }

                return new SavedRateForecast
                {
                    Found = true,
                    Method = string.IsNullOrWhiteSpace(method) ? "сохранённый прогноз" : method,
                    When = createdAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    Labels = labels.ToArray(),
                    Fact = fact.ToArray(),
                    Rate = rate.ToArray()
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public static bool? ReadIncludePlans(string? resultJson)
        {
            if (string.IsNullOrWhiteSpace(resultJson))
                return null;
            try
            {
                using var doc = JsonDocument.Parse(resultJson);
                if (!TryGet(doc.RootElement, "includePlans", out var value))
                    return null;
                return value.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => null
                };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static double? ReadMethod(JsonElement point, string bestKey)
        {
            if (!TryGet(point, "values", out var values) || values.ValueKind != JsonValueKind.Object)
                return null;
            if (!string.IsNullOrWhiteSpace(bestKey) && TryGet(values, bestKey, out var chosen) && chosen.TryGetDouble(out var number))
                return number;
            foreach (var item in values.EnumerateObject())
            {
                if (item.Value.TryGetDouble(out var any))
                    return any;
            }

            return null;
        }

        private static double? ReadNullable(JsonElement parent, string name)
        {
            if (!TryGet(parent, name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                return null;
            return value.TryGetDouble(out var number) ? number : null;
        }

        private static bool TryGet(JsonElement element, string name, out JsonElement value)
        {
            value = default;
            if (element.ValueKind != JsonValueKind.Object)
                return false;
            if (element.TryGetProperty(name, out value))
                return true;
            if (name.Length == 0)
                return false;
            var pascal = char.ToUpperInvariant(name[0]) + name[1..];
            if (element.TryGetProperty(pascal, out value))
                return true;
            var camel = char.ToLowerInvariant(name[0]) + name[1..];
            return element.TryGetProperty(camel, out value);
        }
    }
}
