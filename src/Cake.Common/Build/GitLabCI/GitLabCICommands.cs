// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Cake.Common.Build.GitLabCI.Commands.NuGet;
using Cake.Core;
using Cake.Core.IO;

namespace Cake.Common.Build.GitLabCI;

/// <summary>
/// Provides GitLab CI commands for a current build.
/// </summary>
public sealed class GitLabCICommands
{
    private readonly IFileSystem _fileSystem;
    private readonly GitLabNuGetLoginService _nuGetLoginService;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabCICommands"/> class.
    /// </summary>
    /// <remarks>
    /// Commands created with this constructor do not support <see cref="NuGetLogin(string, CancellationToken)"/>;
    /// use <see cref="GitLabCICommands(IFileSystem, ICakeEnvironment, Func{string, HttpClient})"/> instead.
    /// </remarks>
    /// <param name="fileSystem">The file system.</param>
    public GitLabCICommands(IFileSystem fileSystem)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GitLabCICommands"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="createHttpClient">The http client factory.</param>
    public GitLabCICommands(IFileSystem fileSystem, ICakeEnvironment environment, Func<string, HttpClient> createHttpClient)
        : this(fileSystem)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(createHttpClient);
        _nuGetLoginService = new GitLabNuGetLoginService(environment, createHttpClient);
    }

    /// <summary>
    /// Creates or updates an environment variable for any steps running next in a job.
    /// </summary>
    /// <param name="envPath">Path to env file.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The Value.</param>
    /// <para>Via BuildSystem.</para>
    /// <example>
    /// <code>
    /// if (BuildSystem.GitLabCI.IsRunningOnGitLabCI)
    /// {
    ///     BuildSystem.GitLabCI.Commands.SetEnvironmentVariable("./gitlab.env", "MY_VAR", "value");
    /// }
    /// </code>
    /// </example>
    /// <para>Via GitLabCI.</para>
    /// <example>
    /// <code>
    /// if (GitLabCI.IsRunningOnGitLabCI)
    /// {
    ///     GitLabCI.Commands.SetEnvironmentVariable("./gitlab.env", "MY_VAR", "value");
    /// }
    /// </code>
    /// </example>
    public void SetEnvironmentVariable(FilePath envPath, string key, string value)
    {
        ArgumentNullException.ThrowIfNull(envPath);

        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentNullException(nameof(key));
        }

        ArgumentNullException.ThrowIfNull(value);

        var file = _fileSystem.GetFile(envPath);
        using var stream = file.Open(FileMode.Append, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream);
        writer.Write(key);
        writer.Write('=');
        writer.WriteLine(value);
    }

    /// <summary>
    /// Exchanges a GitLab CI/CD OIDC ID token for a short-lived NuGet.org API key (trusted publishing).
    /// The ID token is read from the <c>NUGET_ID_TOKEN</c> environment variable and exchanged with the
    /// default token service URL <c>https://www.nuget.org/api/v2/token</c>.
    /// The job must declare the ID token in <c>.gitlab-ci.yml</c> with the NuGet.org audience:
    /// <code>
    /// id_tokens:
    ///   NUGET_ID_TOKEN:
    ///     aud: "https://www.nuget.org"
    /// </code>
    /// Each GitLab ID token can be exchanged with nuget.org only once. Reusing a token fails with
    /// <c>401 Unauthorized: This bearer token has already been used</c>. A job that logs in more
    /// than once (several Cake processes, one per target framework, retries) must declare one
    /// <c>id_tokens</c> entry per login and pass its name in <see cref="GitLabNuGetLoginSettings.IdTokenVariable"/>.
    /// <code>
    /// id_tokens:
    ///   NUGET_ID_TOKEN_NET10:
    ///     aud: "https://www.nuget.org"
    ///   NUGET_ID_TOKEN_NET11:
    ///     aud: "https://www.nuget.org"
    /// </code>
    /// <code>
    /// var idTokenVariable = Context.Environment.Runtime.BuiltFramework.Version.Major switch
    /// {
    ///     10 => "NUGET_ID_TOKEN_NET10",
    ///     11 => "NUGET_ID_TOKEN_NET11",
    ///     _ => "NUGET_ID_TOKEN"
    /// };
    /// var apiKey = await GitLabCI.Commands.NuGetLogin(
    ///     new GitLabNuGetLoginSettings(nuGetUserName, idTokenVariable));
    /// </code>
    /// The API key is valid for one hour. GitLab CI/CD does not support masking values at runtime,
    /// so take care not to write the returned API key to the build log.
    /// </summary>
    /// <para>Via BuildSystem.</para>
    /// <example>
    /// <code>
    /// if (BuildSystem.GitLabCI.IsRunningOnGitLabCI)
    /// {
    ///     var apiKey = await BuildSystem.GitLabCI.Commands.NuGetLogin(EnvironmentVariable("NUGET_USERNAME"));
    /// }
    /// </code>
    /// </example>
    /// <para>Via GitLabCI.</para>
    /// <example>
    /// <code>
    /// var nuGetUserName = EnvironmentVariable("NUGET_USERNAME");
    /// var apiKey = await GitLabCI.Commands.NuGetLogin(nuGetUserName);
    ///
    /// var settings = new DotNetNuGetPushSettings
    /// {
    ///     ApiKey = apiKey,
    ///     Source = "https://api.nuget.org/v3/index.json"
    /// };
    ///
    /// foreach (var packageFilePath in GetFiles("./*.nupkg"))
    /// {
    ///     DotNetNuGetPush(packageFilePath, settings);
    /// }
    /// </code>
    /// </example>
    /// <param name="userName">The NuGet.org account user name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The NuGet API key.</returns>
    public Task<string> NuGetLogin(string userName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        return NuGetLogin(new GitLabNuGetLoginSettings(userName), cancellationToken);
    }

    /// <summary>
    /// Exchanges a GitLab CI/CD OIDC ID token for a NuGet API key using the specified ID token variable and token service URL.
    /// The job must declare the ID token variable under <c>id_tokens</c> in <c>.gitlab-ci.yml</c> with <c>aud: "https://www.nuget.org"</c>.
    /// Each GitLab ID token can be exchanged with nuget.org only once. Reusing a token fails with
    /// <c>401 Unauthorized: This bearer token has already been used</c>. A job that logs in more
    /// than once (several Cake processes, one per target framework, retries) must declare one
    /// <c>id_tokens</c> entry per login and pass its name in <see cref="GitLabNuGetLoginSettings.IdTokenVariable"/>.
    /// <code>
    /// id_tokens:
    ///   NUGET_ID_TOKEN_NET10:
    ///     aud: "https://www.nuget.org"
    ///   NUGET_ID_TOKEN_NET11:
    ///     aud: "https://www.nuget.org"
    /// </code>
    /// <code>
    /// var idTokenVariable = Context.Environment.Runtime.BuiltFramework.Version.Major switch
    /// {
    ///     10 => "NUGET_ID_TOKEN_NET10",
    ///     11 => "NUGET_ID_TOKEN_NET11",
    ///     _ => "NUGET_ID_TOKEN"
    /// };
    /// var apiKey = await GitLabCI.Commands.NuGetLogin(
    ///     new GitLabNuGetLoginSettings(nuGetUserName, idTokenVariable));
    /// </code>
    /// The API key is valid for one hour. GitLab CI/CD does not support masking values at runtime,
    /// so take care not to write the returned API key to the build log.
    /// </summary>
    /// <example>
    /// <code>
    /// var loginSettings = new GitLabNuGetLoginSettings(
    ///     UserName: "myorg",
    ///     IdTokenVariable: "MY_NUGET_ID_TOKEN",
    ///     TokenServiceUrl: "https://www.nuget.org/api/v2/token");
    ///
    /// var apiKey = await GitLabCI.Commands.NuGetLogin(loginSettings);
    /// </code>
    /// </example>
    /// <param name="settings">The user name, ID token variable name, and token service URL.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The NuGet API key.</returns>
    public Task<string> NuGetLogin(GitLabNuGetLoginSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (_nuGetLoginService is null)
        {
            throw new InvalidOperationException(
                $"{nameof(NuGetLogin)} is not supported when {nameof(GitLabCICommands)} is created without an environment and HTTP client factory.");
        }

        return _nuGetLoginService.LoginAsync(settings, cancellationToken);
    }
}
