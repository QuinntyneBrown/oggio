using System.Text.Json;

namespace Oggio.Infrastructure.Discovery;

internal static class CityData
{
    public static JsonElement.ArrayEnumerator Records(JsonDocument document)
    {
        var root = document.RootElement;
        if (root.GetProperty("success").GetBoolean())
        {
            var result = root.GetProperty("result");
            var records = result.GetProperty("records");
            if (result.GetProperty("total").GetInt32() == records.GetArrayLength())
                return records.EnumerateArray();
        }
        throw new InvalidDataException("The city schedule is incomplete.");
    }
}
