// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Cake.Common.Build.TrustedPublishing;
using Cake.Core;

namespace Cake.Common.Build.GitLabCI.Commands.NuGet;

/// <summary>
/// Exchanges a GitLab CI/CD OIDC ID token for a NuGet API key via the NuGet token service.
/// </summary>
internal sealed class GitLabNuGetLoginService
{
    private const string UserAgent = "Cake/GitLabCI";

    private readonly ICakeEnvironment _environment;
    private readonly NuGetTokenExchangeService _tokenExchangeService;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabNuGetLoginService"/> class.
    /// </summary>
    /// <param name="environment">The Cake environment.</param>
    /// <param name="createHttpClient">A factory that creates an <see cref="HttpClient"/> for the given logical operation name.</param>
    public GitLabNuGetLoginService(
        ICakeEnvironment environment,
        Func<string, HttpClient> createHttpClient)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        ArgumentNullException.ThrowIfNull(createHttpClient);
        _tokenExchangeService = new NuGetTokenExchangeService(createHttpClient, UserAgent);
    }

    /// <summary>
    /// Reads the GitLab CI/CD ID token from the environment and exchanges it for a NuGet API key.
    /// </summary>
    /// <param name="settings">User name, ID token variable name, and token service URL.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The NuGet API key.</returns>
    public async Task<string> LoginAsync(GitLabNuGetLoginSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.UserName, "userName");
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.IdTokenVariable, "idTokenVariable");
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.TokenServiceUrl, "tokenServiceUrl");

        var oidcJwt = _environment.GetEnvironmentVariable(settings.IdTokenVariable);

        if (string.IsNullOrWhiteSpace(oidcJwt))
        {
            throw new CakeException(
                $"Missing GitLab CI/CD ID token environment variable \"{settings.IdTokenVariable}\". " +
                $"Declare it in .gitlab-ci.yml using id_tokens: {settings.IdTokenVariable}: aud: \"https://www.nuget.org\".");
        }

        return await _tokenExchangeService.ExchangeAsync(settings.UserName, settings.TokenServiceUrl, oidcJwt, cancellationToken).ConfigureAwait(false);
    }
}
