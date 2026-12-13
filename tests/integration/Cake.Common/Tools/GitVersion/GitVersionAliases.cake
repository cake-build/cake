#load "./../../../utilities/xunit.cake"
#load "./../../../utilities/paths.cake"

//////////////////////////////////////////////////////////////////////////////
// Integration tests for GitVersion aliases.
// Verifies GitVersion() runs with GitVersion.Tool 6 and 7 and that legacy
// properties (LegacySemVerPadded, NuGetVersion, etc.) are populated.
// Tools are installed on demand via InstallTool so they are skipped when
// CAKE_SKIP_GITVERSION is "True" (case-insensitive).
//////////////////////////////////////////////////////////////////////////////

public record GitVersionBuildData(bool SkipGitVersion);

public record GitVersionToolCase(
    string Name,
    string PackageVersion,
    ToolVersion MinToolVersion,
    FilePath ConfigFile);

Setup<GitVersionBuildData>(setupContext =>
{
    var skipGitVersion = StringComparer.OrdinalIgnoreCase.Equals("True", EnvironmentVariable("CAKE_SKIP_GITVERSION"));
    return new GitVersionBuildData(skipGitVersion);
});

var gitVersionCases = new GitVersionToolCase[]
{
    new("V6", "6.8.2", ToolVersion.Zero, null),
    new("V7", "7.0.1", 7, Paths.Resources.CombineWithFilePath("./Cake.Common/Tools/GitVersion/GitVersion.v7.yml"))
};

var gitVersionAliases = Task("Cake.Common.Tools.GitVersion.GitVersionAliases");

CakeTaskBuilder previousVersionTask = null;
foreach (var gitVersionCase in gitVersionCases)
{
    var prefix = $"Cake.Common.Tools.GitVersion.GitVersionAliases.{gitVersionCase.Name}";

    var installTask = Task($"{prefix}.Install")
        .WithCriteria<GitVersionBuildData>((context, data) => !data.SkipGitVersion)
        .Does(() =>
        {
            InstallTool($"dotnet:https://api.nuget.org/v3/index.json?package=GitVersion.Tool&version={gitVersionCase.PackageVersion}");
        });

    if (previousVersionTask != null)
    {
        installTask.IsDependentOn(previousVersionTask);
    }

    var defaultTask = Task($"{prefix}.Default")
        .WithCriteria<GitVersionBuildData>((context, data) => !data.SkipGitVersion)
        .IsDependentOn(installTask)
        .Does(() =>
        {
            var result = GitVersion(new GitVersionSettings
            {
                OutputType = GitVersionOutput.Json,
                MinToolVersion = gitVersionCase.MinToolVersion,
                ConfigFile = gitVersionCase.ConfigFile
            });

            Assert.NotNull(result);
            Assert.True(result.Major >= 0, "Major should be non-negative");
            Assert.True(result.Minor >= 0, "Minor should be non-negative");
            Assert.True(result.Patch >= 0, "Patch should be non-negative");
            Assert.NotNull(result.MajorMinorPatch);
            Assert.NotNull(result.SemVer);
            Assert.True(result.VersionSourceDistance.HasValue, "VersionSourceDistance should be set");
            Assert.True(result.VersionSourceDistance >= 0, "VersionSourceDistance should be non-negative");

            if (gitVersionCase.MinToolVersion >= 7)
            {
                Assert.NotNull(result.PreReleaseLabelName);
                Assert.True(result.CommitCountSourceDistance.HasValue, "CommitCountSourceDistance should be set");
                Assert.True(result.CommitCountSourceDistance >= 0, "CommitCountSourceDistance should be non-negative");
            }
        });

    var legacyTask = Task($"{prefix}.LegacyPropertiesPopulated")
        .WithCriteria<GitVersionBuildData>((context, data) => !data.SkipGitVersion)
        .IsDependentOn(installTask)
        .Does(() =>
        {
            var result = GitVersion(new GitVersionSettings
            {
                OutputType = GitVersionOutput.Json,
                MinToolVersion = gitVersionCase.MinToolVersion,
                ConfigFile = gitVersionCase.ConfigFile
            });

            Assert.NotNull(result);
            Assert.NotNull(result.LegacySemVer);
            Assert.NotNull(result.LegacySemVerPadded);
            Assert.NotNull(result.NuGetVersion);
            Assert.NotNull(result.NuGetVersionV2);
            Assert.NotNull(result.CommitsSinceVersionSourcePadded);
            Assert.NotNull(result.BuildMetaDataPadded);
            Assert.NotNull(result.NuGetPreReleaseTag);
            Assert.NotNull(result.NuGetPreReleaseTagV2);
            if (!string.IsNullOrEmpty(result.PreReleaseLabelName) || !string.IsNullOrEmpty(result.PreReleaseLabel))
            {
                Assert.NotNull(result.PreReleaseTag);
                Assert.NotNull(result.PreReleaseTagWithDash);
            }
        });

    var formatTask = Task($"{prefix}.LegacySemVerPadded.Format")
        .WithCriteria<GitVersionBuildData>((context, data) => !data.SkipGitVersion)
        .IsDependentOn(installTask)
        .Does(() =>
        {
            var result = GitVersion(new GitVersionSettings
            {
                OutputType = GitVersionOutput.Json,
                MinToolVersion = gitVersionCase.MinToolVersion,
                ConfigFile = gitVersionCase.ConfigFile
            });

            Assert.NotNull(result.LegacySemVerPadded);
            var preReleaseLabel = result.PreReleaseLabelName ?? result.PreReleaseLabel;
            if (string.IsNullOrEmpty(preReleaseLabel))
            {
                Assert.Equal(result.MajorMinorPatch, result.LegacySemVerPadded);
            }
            else
            {
                Assert.Contains(result.MajorMinorPatch, result.LegacySemVerPadded);
            }
        });

    var versionTask = Task(prefix)
        .IsDependentOn(installTask)
        .IsDependentOn(defaultTask)
        .IsDependentOn(legacyTask)
        .IsDependentOn(formatTask);

    gitVersionAliases.IsDependentOn(versionTask);
    previousVersionTask = versionTask;
}
