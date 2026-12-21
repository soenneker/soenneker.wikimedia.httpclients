using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Wikimedia.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Wikimedia.HttpClients;

///<inheritdoc cref="IWikimediaOpenApiHttpClient"/>
public sealed class WikimediaOpenApiHttpClient : IWikimediaOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _cacheKey = CreateCacheKey();

    private static readonly Uri _prodBaseAddress = new("https://api.wikimedia.org/");

    public WikimediaOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_cacheKey, _config, static config =>
        {
            string? baseUrl = config["Wikimedia:ClientBaseUrl"];
            string accessToken = config["Wikimedia:AccessToken"] ?? config.GetStringStrict("Wikimedia:ApiKey");
            var userAgent = config.GetStringStrict("Wikimedia:UserAgent");
            string authHeaderName = config["Wikimedia:AuthHeaderName"] ?? "Authorization";
            string? template = config["Wikimedia:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? "Bearer " + accessToken : template.Replace("{token}", accessToken, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                    {"User-Agent", userAgent}
                }
            };
        }, cancellationToken);
    }

    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_cacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_cacheKey);
    }
}
