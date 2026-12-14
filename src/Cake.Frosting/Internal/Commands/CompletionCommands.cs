// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Cake.Cli.Completion;
using Cake.Core;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;

namespace Cake.Frosting.Internal;

/// <summary>
/// Generates a shell script for command line tab completion.
/// </summary>
internal sealed class CompletionCommand : Command<CompletionCommandSettings>
{
    private readonly IServiceCollection _services;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompletionCommand"/> class.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public CompletionCommand(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <inheritdoc/>
    public override int Execute(CommandContext context, CompletionCommandSettings settings, System.Threading.CancellationToken cancellationToken)
    {
        using var provider = _services.BuildServiceProvider();
        var console = provider.GetRequiredService<IConsole>();

        if (!CompletionScriptGenerator.TryParse(settings.Shell, out var shell))
        {
            console.WriteErrorLine("Unknown shell '{0}'. Supported shells are bash, zsh, powershell and fish.", settings.Shell);
            return 1;
        }

        var executable = Assembly.GetEntryAssembly()?.GetName().Name ?? "cake";
        console.Write(CompletionScriptGenerator.Generate(shell, executable, [executable]));
        return 0;
    }
}

/// <summary>
/// Settings for the completion script command.
/// </summary>
internal sealed class CompletionCommandSettings : CommandSettings
{
    /// <summary>
    /// Gets or sets the shell to generate a completion script for.
    /// </summary>
    [CommandArgument(0, "<SHELL>")]
    [Description("The shell to generate a completion script for (bash, zsh, powershell or fish).")]
    public string Shell { get; set; }
}

/// <summary>
/// Returns tab completion suggestions for a command line.
/// </summary>
internal sealed class CompleteCommand : Command<CompleteCommandSettings>
{
    private readonly IServiceCollection _services;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompleteCommand"/> class.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public CompleteCommand(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <inheritdoc/>
    public override int Execute(CommandContext context, CompleteCommandSettings settings, System.Threading.CancellationToken cancellationToken)
    {
        using var provider = _services.BuildServiceProvider();
        var console = provider.GetRequiredService<IConsole>();
        var tasks = provider.GetServices<IFrostingTask>().Select(task => task.GetTaskName());

        var options = CompletionOptionFactory.FromSettings(typeof(DefaultCommandSettings), tasks);
        var engine = new CompletionEngine(options);

        foreach (var suggestion in engine.GetCompletions(settings.Line, settings.Position))
        {
            console.WriteLine(suggestion);
        }

        return 0;
    }
}

/// <summary>
/// Settings for the completion command.
/// </summary>
internal sealed class CompleteCommandSettings : CommandSettings
{
    /// <summary>
    /// Gets or sets the command line to complete.
    /// </summary>
    [CommandOption("--line <LINE>")]
    [Description("The command line to complete.")]
    public string Line { get; set; }

    /// <summary>
    /// Gets or sets the cursor position within the command line.
    /// </summary>
    [CommandOption("--position <POSITION>")]
    [Description("The cursor position within the command line.")]
    public int? Position { get; set; }
}
