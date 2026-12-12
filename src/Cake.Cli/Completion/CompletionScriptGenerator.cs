// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Cake.Cli.Completion;

/// <summary>
/// Generates shell scripts that integrate with the hidden <c>__complete</c> command.
/// </summary>
public static class CompletionScriptGenerator
{
    private const string ExecutablePlaceholder = "__CAKE_EXECUTABLE__";
    private const string CommandsPlaceholder = "__CAKE_COMMANDS__";
    private const string FishCommandsPlaceholder = "__CAKE_FISH_COMMANDS__";

    /// <summary>
    /// Attempts to parse the name of a supported shell.
    /// </summary>
    /// <param name="value">The name of the shell.</param>
    /// <param name="shell">The parsed shell.</param>
    /// <returns><c>true</c> if the shell was recognized; otherwise <c>false</c>.</returns>
    public static bool TryParse(string value, out CompletionShell shell)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "bash":
                shell = CompletionShell.Bash;
                return true;
            case "zsh":
                shell = CompletionShell.Zsh;
                return true;
            case "powershell":
            case "pwsh":
                shell = CompletionShell.PowerShell;
                return true;
            case "fish":
                shell = CompletionShell.Fish;
                return true;
            default:
                shell = default;
                return false;
        }
    }

    /// <summary>
    /// Generates a completion script for the specified shell.
    /// </summary>
    /// <param name="shell">The shell to generate a script for.</param>
    /// <param name="executable">The command that should be invoked to get completions, for example <c>dotnet cake</c>.</param>
    /// <param name="commandNames">The command names that the completion script should be registered for.</param>
    /// <returns>The completion script.</returns>
    public static string Generate(
        CompletionShell shell,
        string executable,
        IEnumerable<string> commandNames)
    {
        if (string.IsNullOrWhiteSpace(executable))
        {
            throw new ArgumentException("An executable must be specified.", nameof(executable));
        }

        var commands = (commandNames ?? [])
            .Where(command => !string.IsNullOrWhiteSpace(command))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (commands.Length == 0)
        {
            commands = ["cake"];
        }

        var commandList = string.Join(" ", commands);
        var fishCommands = string.Join(
            Environment.NewLine,
            commands.Select(command => $"complete -c {command} -f -a '(__cake_complete)'"));

        return shell switch
        {
            CompletionShell.Bash => Fill(BashTemplate, executable, commandList, fishCommands),
            CompletionShell.Zsh => Fill(ZshTemplate, executable, commandList, fishCommands),
            CompletionShell.PowerShell => Fill(PowerShellTemplate, executable, commandList, fishCommands),
            CompletionShell.Fish => Fill(FishTemplate, executable, commandList, fishCommands),
            _ => throw new ArgumentOutOfRangeException(nameof(shell), shell, "Unsupported shell.")
        };
    }

    private static string Fill(string template, string executable, string commands, string fishCommands)
    {
        var script = template
            .Replace(ExecutablePlaceholder, executable, StringComparison.Ordinal)
            .Replace(CommandsPlaceholder, commands, StringComparison.Ordinal)
            .Replace(FishCommandsPlaceholder, fishCommands, StringComparison.Ordinal);

        return script.TrimEnd() + Environment.NewLine;
    }

    private const string BashTemplate = """
        # Cake shell completion for bash.
        __cake_complete()
        {
            local IFS=$'\n'
            local suggestions
            suggestions=$(__CAKE_EXECUTABLE__ __complete --line "${COMP_LINE}" --position "${COMP_POINT}" 2>/dev/null)
            COMPREPLY=($(compgen -W "${suggestions}" -- "${COMP_WORDS[COMP_CWORD]}"))
        }
        complete -o default -F __cake_complete __CAKE_COMMANDS__
        """;

    private const string ZshTemplate = """
        #compdef __CAKE_COMMANDS__
        __cake_complete()
        {
            local -a suggestions
            suggestions=("${(@f)$(__CAKE_EXECUTABLE__ __complete --line "$BUFFER" --position "$CURSOR" 2>/dev/null)}")
            compadd -a suggestions
        }
        compdef __cake_complete __CAKE_COMMANDS__
        """;

    private const string PowerShellTemplate = """
        Register-ArgumentCompleter -Native -CommandName __CAKE_COMMANDS__ -ScriptBlock {
            param($wordToComplete, $commandAst, $cursorPosition)
            __CAKE_EXECUTABLE__ __complete --line $commandAst.ToString() --position $cursorPosition 2>$null | ForEach-Object {
                [System.Management.Automation.CompletionResult]::new($_, $_, 'ParameterValue', $_)
            }
        }
        """;

    private const string FishTemplate = """
        function __cake_complete
            set -l line (commandline -cp)
            __CAKE_EXECUTABLE__ __complete --line "$line" --position (string length -- "$line") 2>/dev/null
        end
        __CAKE_FISH_COMMANDS__
        """;
}
