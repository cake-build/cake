#load "./../../../utilities/xunit.cake"
#load "./../../../utilities/paths.cake"
#load "./../../../utilities/io.cake"
#load "./../../../utilities/nuget.cake"

Task("Cake.Common.Build.GitLabCIProvider.Provider")
    .Does(() => {
        Assert.Equal(BuildProvider.GitLabCI, BuildSystem.Provider);
});

Task("Cake.Common.Build.GitLabCIProvider.Environment")
    .Does(() => {
        Information("GitLabCI Provider:");
        Information("  IsRunningOnGitLabCI: {0}", BuildSystem.GitLabCI.IsRunningOnGitLabCI);

        if (!BuildSystem.GitLabCI.IsRunningOnGitLabCI)
        {
            Information("  Not running on GitLab CI");
            return;
        }

        var environment = BuildSystem.GitLabCI.Environment;

        Information("  Server:");
        Information("    Name: {0}", environment.Server.Name);
        Information("    Version: {0}", environment.Server.Version);
        Information("    Revision: {0}", environment.Server.Revision);
        Information("    Url: {0}", environment.Server.Url);

        Information("  Build:");
        Information("    Id: {0}", environment.Build.Id);
        Information("    Reference: {0}", environment.Build.Reference);
        Information("    Tag: {0}", environment.Build.Tag);
        Information("    Name: {0}", environment.Build.Name);
        Information("    Stage: {0}", environment.Build.Stage);
        Information("    RefName: {0}", environment.Build.RefName);
        Information("    Triggered: {0}", environment.Build.Triggered);
        Information("    Manual: {0}", environment.Build.Manual);
        Information("    PipelineId: {0}", environment.Build.PipelineId);
        Information("    PipelineIId: {0}", environment.Build.PipelineIId);
        Information("    Source: {0}", environment.Build.Source);

        Information("  Project:");
        Information("    Id: {0}", environment.Project.Id);
        Information("    Name: {0}", environment.Project.Name);
        Information("    Namespace: {0}", environment.Project.Namespace);
        Information("    Path: {0}", environment.Project.Path);
        Information("    Url: {0}", environment.Project.Url);
        Information("    Directory: {0}", environment.Project.Directory);

        Information("  PullRequest:");
        Information("    IsPullRequest: {0}", environment.PullRequest.IsPullRequest);
        Information("    Id: {0}", environment.PullRequest.Id);
        Information("    IId: {0}", environment.PullRequest.IId);
        Information("    SourceBranch: {0}", environment.PullRequest.SourceBranch);
        Information("    TargetBranch: {0}", environment.PullRequest.TargetBranch);

        Information("  Runner:");
        Information("    Id: {0}", environment.Runner.Id);
        Information("    Description: {0}", environment.Runner.Description);
});

Task("Cake.Common.Build.GitLabCIProvider.Commands.SetEnvironmentVariable")
    .Does(() => {
        // Given
        var envPath = EnsureDirectoryExist(Paths.Temp.Combine("./Cake.Common/Build/GitLabCI"))
                        .CombineWithFilePath($"gitlab_{Context.Environment.Runtime.BuiltFramework.Identifier}_{Context.Environment.Runtime.BuiltFramework.Version}.env");

        if (FileExists(envPath))
        {
            DeleteFile(envPath);
        }

        var value = Context.Environment.Runtime.CakeVersion.ToString(3);

        // When
        GitLabCI.Commands.SetEnvironmentVariable(envPath, "CAKE_VERSION", value);

        // Then
        Assert.Equal($"CAKE_VERSION={value}", System.IO.File.ReadAllText(envPath.FullPath).TrimEnd());
});

Task("Cake.Common.Build.GitLabCIProvider.Commands.NuGetLogin")
    .WithCriteria<GitLabCIData>((context, data) =>
        !string.IsNullOrWhiteSpace(data.NuGetUserName) &&
        !string.IsNullOrWhiteSpace(data.NuGetIdTokenVariable))
    .Does<GitLabCIData>(async data => {
        Information("Using ID token variable: {0}", data.NuGetIdTokenVariable);

        // When (trusted publishing: GitLab id_tokens OIDC JWT → NuGet API key)
        var apiKey = await GitLabCI.Commands.NuGetLogin(new GitLabNuGetLoginSettings(data.NuGetUserName, data.NuGetIdTokenVariable));

        // Then
        Assert.True(!string.IsNullOrWhiteSpace(apiKey));

        if (!string.IsNullOrWhiteSpace(data.NuGetPackageId))
        {
            // Validate the API key against nuget.org using the verify-scope protocol:
            // https://learn.microsoft.com/en-us/nuget/api/nuget-protocols#api-to-request-a-verify-scope-key
            var expires = await NuGetVerifyScopeValidator.ValidateApiKeyAsync(apiKey, data.NuGetPackageId, data.NuGetPackageVersion);
            Information("NuGet verify-scope key expires: {0}", expires);
        }
});

var gitLabCIProviderTask = Task("Cake.Common.Build.GitLabCIProvider")
                                .IsDependentOn("Cake.Common.Build.GitLabCIProvider.Environment");

if (GitLabCI.IsRunningOnGitLabCI)
{
    Setup<GitLabCIData>(context => new GitLabCIData {
        NuGetUserName = EnvironmentVariable("CAKE_INTEGRATIONTEST_NUGET_USERNAME") ?? string.Empty,
        NuGetPackageId = EnvironmentVariable("CAKE_INTEGRATIONTEST_NUGET_PACKAGE_ID") ?? string.Empty,
        NuGetPackageVersion = EnvironmentVariable("CAKE_INTEGRATIONTEST_NUGET_PACKAGE_VERSION") ?? string.Empty,
        NuGetIdTokenVariable = Context.Environment.Runtime.BuiltFramework.Version.Major switch
        {
            10 => "CAKE_INTEGRATIONTEST_NUGET_ID_TOKEN_NET10",
            11 => "CAKE_INTEGRATIONTEST_NUGET_ID_TOKEN_NET11",
            _ => string.Empty
        }
    });

    gitLabCIProviderTask
        .IsDependentOn("Cake.Common.Build.GitLabCIProvider.Provider")
        .IsDependentOn("Cake.Common.Build.GitLabCIProvider.Commands.SetEnvironmentVariable")
        .IsDependentOn("Cake.Common.Build.GitLabCIProvider.Commands.NuGetLogin");
}

public class GitLabCIData
{
    public string NuGetUserName { get; set; }
    public string NuGetPackageId { get; set; }
    public string NuGetPackageVersion { get; set; }
    public string NuGetIdTokenVariable { get; set; }
}
