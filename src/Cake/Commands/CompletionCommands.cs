// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.ComponentModel;
using Cake.Cli.Completion;
using Cake.Core;
using Spectre.Console.Cli;

namespace Cake.Commands;

/// <summary>
/// Generates a shell script for command line tab completion.
/// </summary>
public sealed class CompletionCommand : Command<CompletionCommandSettings>
{
    private readonly IConsole _console;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompletionCommand"/> class.
    /// </summary>
    /// <param name="console">The console.</param>
    public CompletionCommand(IConsole console)
    {
        _console = console ?? throw new ArgumentNullException(nameof(console));
    }

    /// <inheritdoc/>
    public override int Execute(CommandContext context, CompletionCommandSettings settings, System.Threading.CancellationToken cancellationToken)
    {
        if (!CompletionScriptGenerator.TryParse(settings.Shell, out var shell))
        {
            _console.WriteErrorLine("Unknown shell '{0}'. Supported shells are bash, zsh, powershell and fish.", settings.Shell);
            return 1;
        }

        _console.Write(CompletionScriptGenerator.Generate(shell, "dotnet cake", ["cake", "dotnet-cake"]));
        return 0;
    }
}

/// <summary>
/// Settings for the completion script command.
/// </summary>
public sealed class CompletionCommandSettings : CommandSettings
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
public sealed class CompleteCommand : Command<CompleteCommandSettings>
{
    private readonly IConsole _console;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompleteCommand"/> class.
    /// </summary>
    /// <param name="console">The console.</param>
    public CompleteCommand(IConsole console)
    {
        _console = console ?? throw new ArgumentNullException(nameof(console));
    }

    /// <inheritdoc/>
    public override int Execute(CommandContext context, CompleteCommandSettings settings, System.Threading.CancellationToken cancellationToken)
    {
        var options = CompletionOptionFactory.FromSettings(
            typeof(DefaultCommandSettings),
            includeTargetOption: true);

        var engine = new CompletionEngine(options);
        foreach (var suggestion in engine.GetCompletions(settings.Line, settings.Position))
        {
            _console.WriteLine(suggestion);
        }

        return 0;
    }
}

/// <summary>
/// Settings for the completion command.
/// </summary>
public sealed class CompleteCommandSettings : CommandSettings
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
