// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using Cake.Core.Configuration;
using NuGet.Configuration;
using NuGet.Packaging;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using PackageReference = Cake.Core.Packaging.PackageReference;

namespace Cake.NuGet;

internal sealed class NuGetSourceRepositoryProvider
{
    private readonly List<Lazy<INuGetResourceProvider>> _resourceProviders;
    private readonly ISet<SourceRepository> _repositories;
    private readonly ISet<SourceRepository> _primaryRepositories;
    private readonly ISet<SourceRepository> _localRepositories;
    private readonly PackageSourceMapping _packageSourceMapping;
    private readonly string _packageId;
    private readonly SourceRepository _directiveRepository;

    public NuGetSourceRepositoryProvider(ISettings settings, ICakeConfiguration config, PackageReference package, string packagesRoot)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ArgumentNullException.ThrowIfNull(config);

        ArgumentNullException.ThrowIfNull(package);

        _packageId = package.Package;
        _packageSourceMapping = PackageSourceMapping.GetPackageSourceMapping(settings);

        // Create the default v3 resource provider
        _resourceProviders = new List<Lazy<INuGetResourceProvider>>();
        _resourceProviders.AddRange(Repository.Provider.GetCoreV3());

        // Add repositories
        var sourceComparer = new NuGetSourceRepositoryComparer();
        _repositories = new HashSet<SourceRepository>(sourceComparer);
        _primaryRepositories = new HashSet<SourceRepository>(sourceComparer);
        _localRepositories = new HashSet<SourceRepository>(sourceComparer);
        _localRepositories.Add(CreateRepository(packagesRoot));
        _localRepositories.Add(CreateRepository(SettingsUtility.GetGlobalPackagesFolder(settings)));
        _localRepositories.AddRange(SettingsUtility.GetFallbackPackageFolders(settings).Select(CreateRepository));

        var packageSources = SettingsUtility.GetEnabledSources(settings).ToList();

        if (package.Address != null)
        {
            var repository = GetOrCreateRepository(package.Address.AbsoluteUri);

            // Sources specified in directive is always primary.
            _repositories.Add(repository);
            _primaryRepositories.Add(repository);
            _directiveRepository = repository;
        }

        var nugetSources = config.GetValue(Constants.NuGet.Source);
        if (!string.IsNullOrEmpty(nugetSources))
        {
            foreach (var nugetSource in nugetSources.Split(';'))
            {
                if (!string.IsNullOrWhiteSpace(nugetSource))
                {
                    var repository = GetOrCreateRepository(nugetSource);
                    _repositories.Add(repository);

                    // If source is not specified in directive, add it as primary source.
                    if (package.Address == null)
                    {
                        _primaryRepositories.Add(repository);
                    }
                }
            }
        }
        else
        {
            // Only add sources added via NuGet.config if nuget_source configuration value is not specified.
            foreach (var source in packageSources)
            {
                var repository = CreateRepository(source);
                _repositories.Add(repository);

                // If source is not specified in directive, add it as primary source.
                if (package.Address == null)
                {
                    _primaryRepositories.Add(repository);
                }
            }
        }

        SourceRepository GetOrCreateRepository(string source)
        {
            var packageSource = packageSources
                .FirstOrDefault(p => p.Source.Equals(source, StringComparison.OrdinalIgnoreCase));

            return packageSource == null ?
                CreateRepository(source) :
                CreateRepository(packageSource);
        }
    }

    public IEnumerable<SourceRepository> PrimaryRepositories => _primaryRepositories;

    public IEnumerable<SourceRepository> LocalRepositories => _localRepositories;

    public IEnumerable<SourceRepository> Repositories => _repositories;

    /// <summary>
    /// Gets a value indicating whether package source mapping is configured.
    /// </summary>
    public bool IsPackageSourceMappingEnabled => _packageSourceMapping.IsEnabled;

    /// <summary>
    /// Gets the names of the sources that the specified package is mapped to.
    /// </summary>
    /// <param name="packageId">The package ID.</param>
    /// <returns>The names of the mapped sources, or an empty list if there are none.</returns>
    public IReadOnlyList<string> GetMappedSources(string packageId)
        => _packageSourceMapping.GetConfiguredPackageSources(packageId);

    /// <summary>
    /// Filters repositories to those the specified package may be resolved from according to package source mapping.
    /// </summary>
    /// <param name="packageId">The package ID.</param>
    /// <param name="repositories">The repositories to filter.</param>
    /// <returns>The allowed repositories, or all of them if package source mapping isn't configured.</returns>
    public IEnumerable<SourceRepository> FilterRepositories(string packageId, IEnumerable<SourceRepository> repositories)
    {
        if (!_packageSourceMapping.IsEnabled)
        {
            return repositories;
        }

        var mappedSources = GetMappedSources(packageId);

        return repositories.Where(repository =>
            _localRepositories.Contains(repository) ||
            IsDirectiveRepository(packageId, repository) ||
            mappedSources.Contains(repository.PackageSource.Name, StringComparer.OrdinalIgnoreCase));
    }

    // A source specified in the directive is an explicit choice for that package, but not for its dependencies.
    private bool IsDirectiveRepository(string packageId, SourceRepository repository)
    {
        return _directiveRepository != null &&
            packageId.Equals(_packageId, StringComparison.OrdinalIgnoreCase) &&
            repository.PackageSource.Equals(_directiveRepository.PackageSource);
    }

    private SourceRepository CreateRepository(string source)
    {
        return CreateRepository(new PackageSource(source));
    }

    private SourceRepository CreateRepository(PackageSource source)
    {
        return CreateRepository(source, FeedType.Undefined);
    }

    private SourceRepository CreateRepository(PackageSource source, FeedType type)
    {
        return new SourceRepository(source, _resourceProviders, type);
    }
}
