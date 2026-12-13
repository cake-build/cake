// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Text;
using Cake.Common.Build.GitLabCI;
using Cake.Core;
using Cake.Testing;
using NSubstitute;

namespace Cake.Common.Tests.Fixtures.Build;

/// <summary>
/// Provides a fake <see cref="HttpMessageHandler"/> and GitLab CI environment for
/// <see cref="GitLabCICommands.AzureLogin(string, string, CancellationToken)"/> tests.
/// </summary>
internal class GitLabAzureLoginCommandsFixture : HttpMessageHandler
{
    /// <summary>
    /// Default ID token environment variable (matches <see cref="Cake.Common.Build.GitLabCI.Commands.Azure.GitLabAzureLoginSettings"/> default).
    /// </summary>
    public const string DefaultIdTokenVariable = "AZURE_ID_TOKEN";

    /// <summary>
    /// Custom ID token environment variable used in tests that override defaults.
    /// </summary>
    public const string CustomIdTokenVariable = "CUSTOM_AZURE_ID_TOKEN";

    /// <summary>
    /// Test tenant ID used for the token endpoint path.
    /// </summary>
    public const string TenantId = "11111111-1111-1111-1111-111111111111";

    /// <summary>
    /// Test application (client) ID.
    /// </summary>
    public const string ClientId = "22222222-2222-2222-2222-222222222222";

    /// <summary>
    /// Default Entra ID token authority.
    /// </summary>
    public const string DefaultTokenAuthority = "https://login.microsoftonline.com";

    /// <summary>
    /// Custom token authority used to exercise sovereign-cloud endpoints.
    /// </summary>
    public const string CustomTokenAuthority = "https://login.microsoftonline.us";

    /// <summary>
    /// Custom OAuth scope used in tests that override defaults.
    /// </summary>
    public const string CustomScope = "https://graph.microsoft.com/.default";

    /// <summary>
    /// The mocked GitLab CI/CD ID token (JWT).
    /// </summary>
    public const string OidcJwt = "mock-gitlab-oidc-jwt";

    /// <summary>
    /// Entra ID OAuth2 token endpoint for the test tenant (public cloud).
    /// </summary>
    public static readonly string DefaultTokenEndpoint =
        $"{DefaultTokenAuthority}/{TenantId}/oauth2/v2.0/token";

    /// <summary>
    /// Entra ID OAuth2 token endpoint for the custom authority.
    /// </summary>
    public static readonly string CustomTokenEndpoint =
        $"{CustomTokenAuthority}/{TenantId}/oauth2/v2.0/token";

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabAzureLoginCommandsFixture"/> class.
    /// </summary>
    public GitLabAzureLoginCommandsFixture()
    {
        Environment = Substitute.For<ICakeEnvironment>();
        Environment.WorkingDirectory.Returns("/runner/builds");
        Environment.GetSpecialPath(Core.IO.SpecialPath.LocalTemp).Returns("/tmp");
        Environment.GetEnvironmentVariable("CI_SERVER").Returns("yes");
        Environment.GetEnvironmentVariable(DefaultIdTokenVariable).Returns(OidcJwt);
        FileSystem = new FakeFileSystem(Environment);
        FileSystem.CreateDirectory("/tmp");
    }

    /// <summary>
    /// Gets the substituted Cake environment.
    /// </summary>
    public ICakeEnvironment Environment { get; }

    /// <summary>
    /// Gets the fake file system.
    /// </summary>
    public FakeFileSystem FileSystem { get; }

    /// <summary>
    /// Creates <see cref="GitLabCICommands"/> wired to this handler.
    /// </summary>
    /// <returns>A new commands instance.</returns>
    public GitLabCICommands CreateGitLabCICommands()
    {
        return new GitLabCICommands(FileSystem, Environment, _ => new HttpClient(this));
    }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return HandleAsync(request, cancellationToken);
    }

    /// <summary>
    /// Dispatches the request; override in derived fixtures for scenario-specific behavior.
    /// </summary>
    /// <param name="request">The HTTP request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The HTTP response.</returns>
    protected virtual Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is null)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest));
        }

        var absolute = request.RequestUri.AbsoluteUri;

        if (request.Method == HttpMethod.Post
            && absolute == DefaultTokenEndpoint
            && request.Headers.UserAgent.ToString().Contains("Cake/GitLabCI", StringComparison.Ordinal))
        {
            return HandleAzureTokenPostAsync(request, cancellationToken, "expected-access-token");
        }

        if (request.Method == HttpMethod.Post
            && absolute == CustomTokenEndpoint
            && request.Headers.UserAgent.ToString().Contains("Cake/GitLabCI", StringComparison.Ordinal))
        {
            return HandleAzureTokenPostAsync(request, cancellationToken, "expected-access-token-custom-authority");
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static async Task<HttpResponseMessage> HandleAzureTokenPostAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        string accessToken)
    {
        var form = await request.Content!.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!form.Contains("grant_type=client_credentials", StringComparison.Ordinal)
            || !form.Contains("client_assertion_type=urn%3Aietf%3Aparams%3Aoauth%3Aclient-assertion-type%3Ajwt-bearer", StringComparison.Ordinal)
            || !form.Contains($"client_assertion={OidcJwt}", StringComparison.Ordinal)
            || !form.Contains($"client_id={ClientId}", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.BadRequest);
        }

        if (form.Contains($"scope={Uri.EscapeDataString(CustomScope)}", StringComparison.Ordinal))
        {
            accessToken = "expected-access-token-custom-scope";
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($"{{\"access_token\":\"{accessToken}\"}}", Encoding.UTF8, "application/json")
        };
    }
}
