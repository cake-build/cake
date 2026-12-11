// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cake.Core;
using Cake.Core.Diagnostics;
using Cake.Core.IO;
using Cake.Core.Tooling;

namespace Cake.Common.Tools.GitVersion;

/// <summary>
/// The GitVersion runner.
/// </summary>
public sealed class GitVersionRunner : Tool<GitVersionSettings>
{
    private readonly ICakeLog _log;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitVersionRunner"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="processRunner">The process runner.</param>
    /// <param name="tools">The tool locator.</param>
    /// <param name="log">The log.</param>
    public GitVersionRunner(
        IFileSystem fileSystem,
        ICakeEnvironment environment,
        IProcessRunner processRunner,
        IToolLocator tools,
        ICakeLog log) : base(fileSystem, environment, processRunner, tools)
    {
        _log = log;
    }

    /// <summary>
    /// Runs GitVersion and processes the results.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>A task with the GitVersion results.</returns>
    public GitVersion Run(GitVersionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.OutputType != GitVersionOutput.BuildServer)
        {
            var output = string.Empty;
            Run(settings, GetArguments(settings), new ProcessSettings { RedirectStandardOutput = true }, process =>
            {
                output = string.Join('\n', process.GetStandardOutput());
                if (_log.Verbosity < Verbosity.Diagnostic)
                {
                    var errors = Regex.Matches(output, @"( *ERROR:? [^\n]*)\n([^\n]*)").Cast<Match>()
                        .SelectMany(match => new[] { match.Groups[1].Value, match.Groups[2].Value });
                    foreach (var error in errors)
                    {
                        _log.Error(error);
                    }
                }
            });

            var result = JsonSerializer.Deserialize(output, GitVersionJsonContext.DefaultWithConverter.GitVersionInternal)?.GitVersion;
            GitVersionLegacyCompat.PopulateLegacyProperties(result);
            return result;
        }

        Run(settings, GetArguments(settings));

        return new GitVersion();
    }

    private ProcessArgumentBuilder GetArguments(GitVersionSettings settings)
    {
        var builder = new ProcessArgumentBuilder();
        var posix = settings.MinToolVersion?.Major >= 7;

        if (settings.OutputType.HasValue)
        {
            builder.Append(Switch(posix, "-output", "--output"));

            switch (settings.OutputType.Value)
            {
                case GitVersionOutput.Json:
                    builder.Append("json");
                    break;
                case GitVersionOutput.BuildServer:
                    builder.Append("buildserver");
                    break;
                case GitVersionOutput.File:
                    builder.Append("file");

                    if (settings.OutputFile != null)
                    {
                        builder.Append(Switch(posix, "-outputfile", "--output-file"));
                        builder.AppendQuoted(settings.OutputFile.FullPath);
                    }

                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(settings.ShowVariable))
        {
            builder.Append(Switch(posix, "-showvariable", "--show-variable"));
            builder.Append(settings.ShowVariable);
        }

        if (!string.IsNullOrWhiteSpace(settings.UserName))
        {
            builder.Append(Switch(posix, "-u", "--username"));
            builder.AppendQuoted(settings.UserName);

            builder.Append(Switch(posix, "-p", "--password"));
            builder.AppendQuotedSecret(settings.Password);
        }

        if (settings.UpdateAssemblyInfo)
        {
            builder.Append(Switch(posix, "-updateassemblyinfo", "--update-assembly-info"));

            if (settings.UpdateAssemblyInfoFilePath != null)
            {
                builder.AppendQuoted(settings.UpdateAssemblyInfoFilePath.FullPath);
            }
        }

        if (settings.RepositoryPath != null)
        {
            builder.Append(Switch(posix, "-targetpath", "--target-path"));
            builder.AppendQuoted(settings.RepositoryPath.FullPath);
        }
        else if (!string.IsNullOrWhiteSpace(settings.Url))
        {
            builder.Append(Switch(posix, "-url", "--url"));
            builder.AppendQuoted(settings.Url);

            if (!string.IsNullOrWhiteSpace(settings.Branch))
            {
                builder.Append(Switch(posix, "-b", "--branch"));
                builder.Append(settings.Branch);
            }
            else
            {
                _log.Warning("If you leave the branch name for GitVersion unset, it will fallback to the default branch for the repository.");
            }

            if (!string.IsNullOrWhiteSpace(settings.Commit))
            {
                builder.Append(Switch(posix, "-c", "--commit"));
                builder.AppendQuoted(settings.Commit);
            }

            if (settings.DynamicRepositoryPath != null)
            {
                builder.Append(Switch(posix, "-dynamicRepoLocation", "--dynamic-repo-location"));
                builder.AppendQuoted(settings.DynamicRepositoryPath.FullPath);
            }
        }

        if (settings.LogFilePath != null)
        {
            builder.Append(Switch(posix, "-l", "--log-file"));
            builder.AppendQuoted(settings.LogFilePath.FullPath);
        }

        if (settings.ConfigFile != null)
        {
            builder.Append(Switch(posix, "-config", "--config"));
            builder.AppendQuoted(settings.ConfigFile.FullPath);
        }

        if (settings.NoFetch)
        {
            builder.Append(Switch(posix, "-nofetch", "--no-fetch"));
        }

        if (settings.NoCache)
        {
            builder.Append(Switch(posix, "-nocache", "--no-cache"));
        }

        if (settings.NoNormalize)
        {
            builder.Append(Switch(posix, "-nonormalize", "--no-normalize"));
        }

        if (settings.Diag)
        {
            builder.Append(Switch(posix, "-diag", "--diagnose"));
        }

        if (settings.UpdateProjectFiles)
        {
            builder.Append(Switch(posix, "-updateprojectfiles", "--update-project-files"));
        }

        if (settings.EnsureAssemblyInfo)
        {
            builder.Append(Switch(posix, "-ensureassemblyinfo", "--ensure-assembly-info"));
        }

        if (settings.UpdateWixVersionFile)
        {
            builder.Append(Switch(posix, "-updatewixversionfile", "--update-wix-version-file"));
        }

        var verbosity = Switch(posix, "-verbosity", "--verbosity");
        if (settings.Verbosity.HasValue)
        {
            switch (settings.Verbosity.Value)
            {
                case GitVersionVerbosity.Quiet:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Quiet));
                    break;
                case GitVersionVerbosity.Diagnostic:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Diagnostic));
                    break;
                case GitVersionVerbosity.Verbose:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Verbose));
                    break;
                case GitVersionVerbosity.Normal:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Normal));
                    break;
                case GitVersionVerbosity.Minimal:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Minimal));
                    break;
            }
        }
        else
        {
            switch (_log.Verbosity)
            {
                case Verbosity.Quiet:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Quiet));
                    break;
                case Verbosity.Diagnostic:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Diagnostic));
                    break;
                case Verbosity.Verbose:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Verbose));
                    break;
                case Verbosity.Minimal:
                    builder.Append(verbosity);
                    builder.Append(nameof(Verbosity.Minimal));
                    break;
            }
        }

        return builder;
    }

    private static string Switch(bool posix, string legacyName, string posixName)
        => posix ? posixName : legacyName;

    /// <summary>
    /// Gets the name of the tool.
    /// </summary>
    /// <returns>The name of the tool.</returns>
    protected override string GetToolName()
    {
        return "GitVersion";
    }

    /// <summary>
    /// Gets the possible names of the tool executable.
    /// </summary>
    /// <returns>The tool executable name.</returns>
    protected override IEnumerable<string> GetToolExecutableNames()
    {
        return new[] { "GitVersion.exe", "dotnet-gitversion", "dotnet-gitversion.exe" };
    }
}
