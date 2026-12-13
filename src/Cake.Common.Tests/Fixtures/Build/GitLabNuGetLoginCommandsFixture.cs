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
/// <see cref="GitLabCICommands.NuGetLogin(string, CancellationToken)"/> tests.
/// </summary>
internal class GitLabNuGetLoginCommandsFixture : HttpMessageHandler
{
    /// <summary>
    /// NuGet token service URL used in tests that override defaults.
    /// </summary>
    public const string TokenServiceUrl = "https://nuget.example/api/v2/token";

    /// <summary>
    /// Default NuGet token service URL (matches <see cref="Cake.Common.Build.GitLabCI.Commands.NuGet.GitLabNuGetLoginSettings"/> default).
    /// </summary>
    public const string DefaultTokenServiceUrl = "https://www.nuget.org/api/v2/token";

    /// <summary>
    /// Default ID token environment variable (matches <see cref="Cake.Common.Build.GitLabCI.Commands.NuGet.GitLabNuGetLoginSettings"/> default).
    /// </summary>
    public const string DefaultIdTokenVariable = "NUGET_ID_TOKEN";

    /// <summary>
    /// Custom ID token environment variable used in tests that override defaults.
    /// </summary>
    public const string CustomIdTokenVariable = "CUSTOM_NUGET_ID_TOKEN";

    /// <summary>
    /// The mocked GitLab CI/CD ID token (JWT).
    /// </summary>
    public const string OidcJwt = "mock-gitlab-oidc-jwt";

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabNuGetLoginCommandsFixture"/> class.
    /// </summary>
    public GitLabNuGetLoginCommandsFixture()
    {
        Environment = Substitute.For<ICakeEnvironment>();
        Environment.WorkingDirectory.Returns("/runner/builds");
        Environment.GetEnvironmentVariable("CI_SERVER").Returns("yes");
        Environment.GetEnvironmentVariable(DefaultIdTokenVariable).Returns(OidcJwt);
        FileSystem = new FakeFileSystem(Environment);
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
    /// Gets the body of the last token exchange request.
    /// </summary>
    public string LastRequestBody { get; private set; }

    /// <summary>
    /// Creates <see cref="GitLabCICommands"/> wired to this handler.
    /// </summary>
    /// <returns>A new commands instance.</returns>
    public GitLabCICommands CreateGitLabCICommands()
    {
        return new GitLabCICommands(FileSystem, Environment, _ => new HttpClient(this));
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return await HandleAsync(request, cancellationToken);
    }

    /// <summary>
    /// Dispatches the request; override in derived fixtures for scenario-specific behavior.
    /// </summary>
    /// <param name="request">The HTTP request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The HTTP response.</returns>
    protected virtual Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is null
            || request.Method != HttpMethod.Post
            || request.Headers.Authorization?.Scheme != "Bearer"
            || request.Headers.Authorization.Parameter != OidcJwt
            || !request.Headers.UserAgent.ToString().Contains("Cake/GitLabCI", StringComparison.Ordinal))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        var apiKey = request.RequestUri.AbsoluteUri switch
        {
            TokenServiceUrl => "expected-api-key",
            DefaultTokenServiceUrl => "expected-api-key-default-url",
            _ => null
        };

        if (apiKey is null)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $$"""
                {
                    "apiKey": "{{apiKey}}"
                }
                """,
                Encoding.UTF8,
                "application/json")
        });
    }
}
