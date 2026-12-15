using System.Text.Json;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

// Search runs on a saved snapshot. Raw tags and publisher text must be gone.
internal static class ActivitySearch
{
    public static Listing AfterStorage(Listing item)
    {
        var catalog = LocalData.Load();
        var saved = JsonSerializer.SerializeToUtf8Bytes(item);
        var restored = JsonSerializer.Deserialize<Listing>(saved)!;
        Assert.Empty(restored.Tags);
        return Assert.Single(SearchTopics.Include([restored], catalog));
    }
}
