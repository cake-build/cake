// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cake.Core;
using Cake.Core.IO;

namespace Cake.Common.Build.TrustedPublishing;

/// <summary>
/// Exchanges a CI provider issued OIDC JWT for an Azure AD access token (workload identity federation),
/// or writes the JWT to a file for Azure.Identity <c>WorkloadIdentityCredential</c>.
/// </summary>
internal sealed class AzureTokenExchangeService
{
    private const string GrantType = "client_credentials";
    private const string ClientAssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";
    private const string DefaultTokenAuthority = "https://login.microsoftonline.com";

    private readonly Func<string, HttpClient> _createHttpClient;
    private readonly string _userAgent;

    /// <summary>
    /// Initializes a new instance of the <see cref="AzureTokenExchangeService"/> class.
    /// </summary>
    /// <param name="createHttpClient">A factory that creates an <see cref="HttpClient"/> for the given logical operation name.</param>
    /// <param name="userAgent">The User-Agent sent to the token endpoint.</param>
    public AzureTokenExchangeService(Func<string, HttpClient> createHttpClient, string userAgent)
    {
        _createHttpClient = createHttpClient ?? throw new ArgumentNullException(nameof(createHttpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);
        _userAgent = userAgent;
    }

    /// <summary>
    /// Exchanges the OIDC JWT for an Azure AD access token.
    /// </summary>
    /// <param name="tenantId">The Entra ID tenant ID.</param>
    /// <param name="clientId">The application (client) ID.</param>
    /// <param name="scope">The OAuth scope for the access token.</param>
    /// <param name="tokenAuthority">Optional authority host; defaults to the public Azure cloud login endpoint.</param>
    /// <param name="oidcJwt">The OIDC JWT issued by the CI provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The Azure AD access token.</returns>
    public async Task<string> ExchangeAsync(
        string tenantId,
        string clientId,
        string scope,
        string tokenAuthority,
        string oidcJwt,
        CancellationToken cancellationToken)
    {
        var authority = string.IsNullOrWhiteSpace(tokenAuthority)
            ? DefaultTokenAuthority
            : tokenAuthority.TrimEnd('/');
        var tokenEndpoint = $"{authority}/{tenantId}/oauth2/v2.0/token";

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["scope"] = scope,
            ["grant_type"] = GrantType,
            ["client_assertion_type"] = ClientAssertionType,
            ["client_assertion"] = oidcJwt
        });

        using var httpClient = _createHttpClient(nameof(ExchangeAsync));
        using var request = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint) { Content = content };
        request.Headers.UserAgent.ParseAdd(_userAgent);

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var message = BuildAzureTokenErrorMessage(response.StatusCode, errorBody);
            throw new CakeException(message);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var tokenPayload = await JsonSerializer.DeserializeAsync(
            stream,
            AzureTokenExchangeJsonContext.Default.AzureOAuthTokenResponse,
            cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(tokenPayload?.AccessToken))
        {
            throw new CakeException("Azure token response did not contain \"access_token\".");
        }

        return tokenPayload.AccessToken;
    }

    /// <summary>
    /// Writes the OIDC JWT to a file for Azure.Identity <c>WorkloadIdentityCredential</c>.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="environment">The Cake environment (used for the default temp path).</param>
    /// <param name="federatedTokenFile">
    /// Destination file path. If <see langword="null"/>, a unique file name under
    /// <see cref="ICakeEnvironment.GetSpecialPath(SpecialPath)"/> with <see cref="SpecialPath.LocalTemp"/> is used.
    /// </param>
    /// <param name="oidcJwt">The OIDC JWT issued by the CI provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The path written.</returns>
    public async Task<FilePath> WriteFederatedTokenFileAsync(
        IFileSystem fileSystem,
        ICakeEnvironment environment,
        FilePath federatedTokenFile,
        string oidcJwt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);

        var outputPath = federatedTokenFile ?? GetDefaultFederatedTokenFilePath(environment);

        EnsureParentDirectoryExists(fileSystem, outputPath);

        var file = fileSystem.GetFile(outputPath);
        await using var stream = file.Open(FileMode.Create, FileAccess.Write, FileShare.None);
        var bytes = Encoding.UTF8.GetBytes(oidcJwt);
        await stream.WriteAsync(bytes.AsMemory(0, bytes.Length), cancellationToken).ConfigureAwait(false);

        return outputPath;
    }

    private static FilePath GetDefaultFederatedTokenFilePath(ICakeEnvironment environment)
    {
        var baseDirectory = environment.GetSpecialPath(SpecialPath.LocalTemp);
        var id = Guid.CreateVersion7().ToString("n");
        return baseDirectory.CombineWithFilePath(new FilePath($"cake-azure-fed-{id}.jwt"));
    }

    private static void EnsureParentDirectoryExists(IFileSystem fileSystem, FilePath filePath)
    {
        var parent = filePath.GetDirectory();
        if (parent is null)
        {
            return;
        }

        fileSystem.GetDirectory(parent).Create();
    }

    private static string BuildAzureTokenErrorMessage(HttpStatusCode statusCode, string errorBody)
    {
        var errorMessage = $"Azure token request failed ({(int)statusCode} {statusCode})";

        try
        {
            var errorJson = JsonSerializer.Deserialize(
                errorBody,
                AzureTokenExchangeJsonContext.Default.AzureOAuthErrorResponse);

            if (!string.IsNullOrEmpty(errorJson?.Error))
            {
                var detail = string.IsNullOrEmpty(errorJson.ErrorDescription)
                    ? errorJson.Error
                    : $"{errorJson.Error}: {errorJson.ErrorDescription}";
                return $"{errorMessage}: {detail}";
            }
        }
        catch (JsonException)
        {
            // Fall through to raw body
        }

        return $"{errorMessage}: {errorBody}";
    }
}
