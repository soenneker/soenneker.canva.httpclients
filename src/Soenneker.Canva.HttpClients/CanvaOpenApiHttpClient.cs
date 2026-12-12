using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Canva.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Canva.HttpClients;

/// <inheritdoc cref="ICanvaOpenApiHttpClient" />
public sealed class CanvaOpenApiHttpClient : ICanvaOpenApiHttpClient
{
    private readonly string _httpClientCacheKey = $"{nameof(CanvaOpenApiHttpClient)}:{Guid.NewGuid():N}";

    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private const string _prodBaseUrl = "https://api.canva.com/rest";

    public CanvaOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_httpClientCacheKey, (config: _config, baseUrl: _config["Canva:ClientBaseUrl"] ?? _prodBaseUrl), static state =>
        {
            var apiKey = state.config.GetStringStrict("Canva:AccessToken");
            string authHeaderName = state.config["Canva:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = state.config["Canva:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = new Uri(state.baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_httpClientCacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_httpClientCacheKey);
    }
}
