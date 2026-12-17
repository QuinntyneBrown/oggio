using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Azure.Core;
using Oggio.Application.Recommendations;

namespace Oggio.Infrastructure.Recommendations;

/// <summary>
/// Azure OpenAI's embeddings, signed in with the host's managed identity, or <c>az login</c> locally. There are no
/// keys. Only public event text is ever sent (L2-323).
/// </summary>
/// <param name="endpoint"><c>Embeddings:Endpoint</c>, such as https://oggio.openai.azure.com/.</param>
/// <param name="deployment"><c>Embeddings:Deployment</c>, the deployment of text-embedding-3-small.</param>
public sealed class AzureOpenAiEmbeddings(HttpClient http, TokenCredential credential, Uri endpoint, string deployment) : IEmbeddings
{
    public const string ApiVersion = "2024-10-21";
    private static readonly string[] Scopes = ["https://cognitiveservices.azure.com/.default"];

    private sealed record Request([property: JsonPropertyName("input")] IReadOnlyList<string> Input,
        [property: JsonPropertyName("dimensions")] int Dimensions);
    private sealed record Item([property: JsonPropertyName("index")] int Index, [property: JsonPropertyName("embedding")] float[] Embedding);
    private sealed record Answer([property: JsonPropertyName("data")] Item[] Data);

    public async Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken token)
    {
        var access = await credential.GetTokenAsync(new TokenRequestContext(Scopes), token);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            new Uri(endpoint, $"openai/deployments/{Uri.EscapeDataString(deployment)}/embeddings?api-version={ApiVersion}"))
        {
            Content = JsonContent.Create(new Request(texts, EventVector.Dimensions))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access.Token);
        using var response = await http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<Answer>(token) ?? throw new InvalidOperationException("No embeddings.");
        if (answer.Data.Length != texts.Count) throw new InvalidOperationException("The model answered with the wrong number of vectors.");
        return [.. answer.Data.OrderBy(item => item.Index).Select(item => item.Embedding)];
    }
}
