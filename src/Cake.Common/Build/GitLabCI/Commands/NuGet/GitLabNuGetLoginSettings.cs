// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Cake.Common.Build.GitLabCI.Commands.NuGet;

/// <summary>
/// Configuration for exchanging a GitLab CI/CD OIDC ID token for a NuGet API key via the NuGet token service.
/// </summary>
/// <param name="UserName">The NuGet.org account user name.</param>
/// <param name="IdTokenVariable">
/// The name of the environment variable holding the GitLab CI/CD ID token, as declared under the job's
/// <c>id_tokens</c> keyword in <c>.gitlab-ci.yml</c> (with <c>aud: "https://www.nuget.org"</c>).
/// Each GitLab ID token can be exchanged with nuget.org only once; reusing a token fails with
/// <c>401 Unauthorized: This bearer token has already been used</c>. A job that calls
/// <c>NuGetLogin</c> more than once (several Cake processes, one per target framework, retries)
/// must declare a separate <c>id_tokens</c> entry per login and pass that variable name here.
/// </param>
/// <param name="TokenServiceUrl">The NuGet token service URL.</param>
public record GitLabNuGetLoginSettings(
    string UserName,
    string IdTokenVariable = "NUGET_ID_TOKEN",
    string TokenServiceUrl = "https://www.nuget.org/api/v2/token");
