#load "GitHubActions/GitHubActionsProvider.cake"
#load "AzurePipelines/AzurePipelinesProvider.cake"
#load "GitLabCI/GitLabCIProvider.cake"
#load "WoodpeckerCI/WoodpeckerCIProvider.cake"
#load "Rwx/RwxProvider.cake"

Task("Cake.Common.Build.BuildSystemAliases.BuildProvider")
    .DoesForEach(
        () => Enum.GetValues(typeof(BuildProvider)).OfType<BuildProvider>(),
        item => {
            Information("{0}: {1}", item, (BuildSystem.Provider & item) == item);
        });


Task("Cake.Common.Build.BuildSystemAliases")
    .IsDependentOn("Cake.Common.Build.BuildSystemAliases.BuildProvider")
    .IsDependentOn("Cake.Common.Build.GitHubActionsProvider")
    .IsDependentOn("Cake.Common.Build.AzurePipelinesProvider")
    .IsDependentOn("Cake.Common.Build.GitLabCIProvider")
    .IsDependentOn("Cake.Common.Build.WoodpeckerCIProvider")
    .IsDependentOn("Cake.Common.Build.RwxProvider");