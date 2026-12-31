// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Linq;
using Cake.Common.Build.Bitrise.Data;
using Cake.Core;
using Cake.Core.Diagnostics;
using Cake.Core.IO;

namespace Cake.Common.Build.Bitrise;

/// <summary>
/// Responsible for communicating with Bitrise.
/// </summary>
public sealed class BitriseProvider : IBitriseProvider
{
    private readonly ICakeEnvironment _environment;
    private readonly IProcessRunner _processRunner;
    private readonly ICakeLog _log;

    /// <inheritdoc/>
    public bool IsRunningOnBitrise => !string.IsNullOrWhiteSpace(_environment.GetEnvironmentVariable("BITRISE_BUILD_URL"));

    /// <inheritdoc/>
    public BitriseEnvironmentInfo Environment { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BitriseProvider"/> class.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="processRunner">The process runner.</param>
    /// <param name="log">The log.</param>
    public BitriseProvider(ICakeEnvironment environment, IProcessRunner processRunner, ICakeLog log)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        Environment = new BitriseEnvironmentInfo(_environment);
    }

    /// <inheritdoc/>
    public void SetEnvironmentString(string variable, string value)
    {
        var arguments = new ProcessArgumentBuilder()
            .Append("add")
            .Append("--key")
            .Append(variable)
            .Append("--value")
            .AppendQuoted(value);

        var process = _processRunner.Start("envman", new ProcessSettings
        {
            Arguments = arguments,
            RedirectStandardError = true,
            RedirectedStandardErrorHandler = error =>
            {
                if (!string.IsNullOrWhiteSpace(error))
                {
                    _log.Warning(error);
                }
                return error;
            },
        });
        process.WaitForExit();

        var exitCode = process.GetExitCode();

        if (exitCode != 0)
        {
            var errors = process.GetStandardError().ToArray();
            var errorDetails = (errors.Length > 0)
                ? $"{System.Environment.NewLine}Bitrise provided the following details:{System.Environment.NewLine}{string.Join(System.Environment.NewLine, errors)}"
                : string.Empty;
            throw new CakeException($"BitriseProvider SetEnvironmentString failed ({exitCode}).{errorDetails}");
        }
    }
}
