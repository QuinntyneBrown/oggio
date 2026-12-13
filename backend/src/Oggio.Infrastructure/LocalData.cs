using System.Text.Json;
using Oggio.Domain;
namespace Oggio.Infrastructure;

public static class LocalData
{
    public static Catalog Load()
    {
        using var data = typeof(LocalData).Assembly.GetManifestResourceStream("Oggio.Infrastructure.catalog.json")!;
        return JsonSerializer.Deserialize<Catalog>(data)!;
    }
}
