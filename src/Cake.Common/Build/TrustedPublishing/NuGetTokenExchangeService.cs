// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cake.Core;

namespace Cake.Common.Build.TrustedPublishing;

/// <summary>
/// Exchanges a CI provider issued OIDC token for a short-lived NuGet API key via the NuGet token service
/// (NuGet trusted publishing).
/// </summary>
internal sealed class NuGetTokenExchangeService
{
    private readonly Func<string, HttpClient> _createHttpClient;
    private readonly string _userAgent;

    /// <summary>
    /// Initializes a new instance of the <see cref="NuGetTokenExchangeService"/> class.
    /// </summary>
    /// <param name="createHttpClient">A factory that creates an <see cref="HttpClient"/> for the given logical operation name.</param>
    /// <param name="userAgent">The User-Agent sent to the token service.</param>
    public NuGetTokenExchangeService(Func<string, HttpClient> createHttpClient, string userAgent)
    {
        _createHttpClient = createHttpClient ?? throw new ArgumentNullException(nameof(createHttpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);
        _userAgent = userAgent;
    }

    /// <summary>
    /// Exchanges the OIDC token for a NuGet API key.
    /// </summary>
    /// <param name="userName">The NuGet user name (profile name, not email).</param>
    /// <param name="tokenServiceUrl">The NuGet token service URL.</param>
    /// <param name="oidcJwt">The OIDC JWT issued by the CI provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The NuGet API key.</returns>
    public async Task<string> ExchangeAsync(
        string userName,
        string tokenServiceUrl,
        string oidcJwt,
        CancellationToken cancellationToken)
    {
        var body = new NuGetTokenExchangeRequest(userName, "ApiKey");

        var json = JsonSerializer.SerializeToUtf8Bytes(body, NuGetTokenExchangeJsonContext.Default.NuGetTokenExchangeRequest);

        using var httpClient = _createHttpClient("ExchangeForNuGetApiKeyAsync");
        using var request = new HttpRequestMessage(HttpMethod.Post, tokenServiceUrl)
        {
            Content = new ByteArrayContent(json)
        };

        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", oidcJwt);
        request.Headers.UserAgent.ParseAdd(_userAgent);

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var message = BuildTokenExchangeErrorMessage(response.StatusCode, errorBody);
            throw new CakeException(message);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var exchange = await JsonSerializer.DeserializeAsync(
            stream,
            NuGetTokenExchangeJsonContext.Default.NuGetTokenExchangeResponse,
            cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(exchange?.ApiKey))
        {
            throw new CakeException("Response did not contain \"apiKey\".");
        }

        return exchange.ApiKey;
    }

    private static string BuildTokenExchangeErrorMessage(HttpStatusCode statusCode, string errorBody)
    {
        var errorMessage = $"Token exchange failed ({(int)statusCode} {statusCode})";

        try
        {
            var errorJson = JsonSerializer.Deserialize(
                errorBody,
                NuGetTokenExchangeJsonContext.Default.NuGetTokenErrorResponse);

            if (!string.IsNullOrEmpty(errorJson?.Error))
            {
                return $"{errorMessage}: {errorJson.Error}";
            }
        }
        catch (JsonException)
        {
            // Fall through to raw body
        }

        return $"{errorMessage}: {errorBody}";
    }
}
