// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Cake.Common.Build.TrustedPublishing;
using Cake.Core;
using Cake.Core.IO;

namespace Cake.Common.Build.GitLabCI.Commands.Azure;

/// <summary>
/// Reads a GitLab CI/CD OIDC ID token and exchanges it for an Azure AD access token,
/// or writes the OIDC JWT to a file for Azure.Identity <c>WorkloadIdentityCredential</c>.
/// </summary>
internal sealed class GitLabAzureLoginService
{
    private const string UserAgent = "Cake/GitLabCI";

    private readonly ICakeEnvironment _environment;
    private readonly IFileSystem _fileSystem;
    private readonly AzureTokenExchangeService _tokenExchangeService;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabAzureLoginService"/> class.
    /// </summary>
    /// <param name="environment">The Cake environment.</param>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="createHttpClient">A factory that creates an <see cref="HttpClient"/> for the given logical operation name.</param>
    public GitLabAzureLoginService(
        ICakeEnvironment environment,
        IFileSystem fileSystem,
        Func<string, HttpClient> createHttpClient)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        ArgumentNullException.ThrowIfNull(createHttpClient);
        _tokenExchangeService = new AzureTokenExchangeService(createHttpClient, UserAgent);
    }

    /// <summary>
    /// Reads the GitLab CI/CD ID token from the environment and exchanges it for an Azure AD access token.
    /// </summary>
    /// <param name="settings">Tenant, client, scope, ID token variable, and optional authority.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The Azure AD access token.</returns>
    public async Task<string> LoginAsync(GitLabAzureLoginSettings settings, CancellationToken cancellationToken)
    {
        ValidateSettings(settings, requireScope: true);

        var oidcJwt = GetGitLabOidcJwt(settings.IdTokenVariable);

        return await _tokenExchangeService.ExchangeAsync(
            settings.TenantId,
            settings.ClientId,
            settings.Scope,
            settings.TokenAuthority,
            oidcJwt,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads the GitLab CI/CD ID token from the environment and writes it to a file so child processes can use
    /// <c>WorkloadIdentityCredential</c> (with <c>AZURE_FEDERATED_TOKEN_FILE</c> and related env vars).
    /// </summary>
    /// <param name="settings">Tenant, client, and ID token variable; scope and token authority are ignored.</param>
    /// <param name="federatedTokenFile">
    /// Destination file path. If <see langword="null"/>, a unique file name under
    /// <see cref="ICakeEnvironment.GetSpecialPath(SpecialPath)"/> with <see cref="SpecialPath.LocalTemp"/> is used.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Tenant ID, client ID, and path to the federated token file.</returns>
    public async Task<GitLabAzureWorkloadIdentityInfo> PrepareWorkloadIdentityAsync(
        GitLabAzureLoginSettings settings,
        FilePath federatedTokenFile,
        CancellationToken cancellationToken)
    {
        ValidateSettings(settings, requireScope: false);

        var oidcJwt = GetGitLabOidcJwt(settings.IdTokenVariable);

        var outputPath = await _tokenExchangeService.WriteFederatedTokenFileAsync(
            _fileSystem,
            _environment,
            federatedTokenFile,
            oidcJwt,
            cancellationToken).ConfigureAwait(false);

        return new GitLabAzureWorkloadIdentityInfo(settings.TenantId, settings.ClientId, outputPath);
    }

    private static void ValidateSettings(GitLabAzureLoginSettings settings, bool requireScope)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.TenantId, "tenantId");
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.ClientId, "clientId");
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.IdTokenVariable, "idTokenVariable");

        if (requireScope)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(settings.Scope, "scope");
        }
    }

    private string GetGitLabOidcJwt(string idTokenVariable)
    {
        var oidcJwt = _environment.GetEnvironmentVariable(idTokenVariable);

        if (string.IsNullOrWhiteSpace(oidcJwt))
        {
            throw new CakeException(
                $"Missing GitLab CI/CD ID token environment variable \"{idTokenVariable}\". " +
                $"Declare it in .gitlab-ci.yml using id_tokens: {idTokenVariable}: aud: \"api://AzureADTokenExchange\".");
        }

        return oidcJwt;
    }
}
