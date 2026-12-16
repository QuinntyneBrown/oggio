using Oggio.Infrastructure.Discovery;

namespace Oggio.Infrastructure.Scores;

public static class ScoreModel
{
    // The rating service needs an HTTPS endpoint without a query, a model name and a credential.
    public static FactorRater? Configured(string? endpoint, string? model, string? key, Func<HttpClient> client) =>
        Facts.PublicLink(endpoint) && new Uri(endpoint!) is { Fragment.Length: 0, Query.Length: 0 } uri &&
        !string.IsNullOrWhiteSpace(model) && !string.IsNullOrWhiteSpace(key)
            ? new(client(), uri, model, key) : null;
}
