// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cake.Cli.Completion;

/// <summary>
/// Provides tab completion suggestions for a command line.
/// </summary>
public sealed class CompletionEngine
{
    private readonly IReadOnlyList<CompletionOption> _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompletionEngine"/> class.
    /// </summary>
    /// <param name="options">The options that can be completed.</param>
    public CompletionEngine(IEnumerable<CompletionOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = [.. options];
    }

    /// <summary>
    /// Gets the completion suggestions for the specified command line.
    /// </summary>
    /// <param name="commandLine">The current command line.</param>
    /// <param name="position">The optional cursor position within the command line.</param>
    /// <returns>The completion suggestions.</returns>
    public IReadOnlyList<string> GetCompletions(string commandLine, int? position = null)
    {
        commandLine ??= string.Empty;

        if (position is int cursor && cursor >= 0 && cursor <= commandLine.Length)
        {
            commandLine = commandLine[..cursor];
        }

        var tokens = Tokenize(commandLine);
        var endsWithWhitespace = commandLine.Length > 0 && char.IsWhiteSpace(commandLine[^1]);

        var current = endsWithWhitespace
            ? string.Empty
            : tokens.Count > 0 ? tokens[^1] : string.Empty;

        var previous = endsWithWhitespace
            ? tokens.Count > 0 ? tokens[^1] : null
            : tokens.Count > 1 ? tokens[^2] : null;

        // Complete an option value specified as --option=value.
        var separator = current.IndexOf('=');
        if (!endsWithWhitespace && separator > 0 && current.StartsWith("-", StringComparison.Ordinal))
        {
            var option = FindOption(current[..separator]);
            if (option is { HasValue: true })
            {
                return Filter(option.Values, current[(separator + 1)..]);
            }
        }

        // Complete the value of the previous option.
        if (previous != null)
        {
            var option = FindOption(previous);
            if (option is { HasValue: true })
            {
                return Filter(option.Values, current);
            }
        }

        // Complete option names when the user is starting a new token or typing a switch.
        if (endsWithWhitespace || current.Length == 0 || current.StartsWith("-", StringComparison.Ordinal))
        {
            return Filter(GetOptionNames(), current);
        }

        return [];
    }

    private IEnumerable<string> GetOptionNames()
    {
        return _options
            .SelectMany(option => option.Names)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase);
    }

    private CompletionOption FindOption(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _options.FirstOrDefault(
            option => option.Names.Any(optionName => optionName.Equals(name, StringComparison.OrdinalIgnoreCase)));
    }

    private static IReadOnlyList<string> Filter(IEnumerable<string> values, string prefix)
    {
        if (values == null)
        {
            return [];
        }

        prefix ??= string.Empty;

        return [.. values
            .Where(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)];
    }

    private static List<string> Tokenize(string commandLine)
    {
        var result = new List<string>();
        var builder = new StringBuilder();
        var quote = '\0';
        var escaped = false;
        var hasToken = false;

        foreach (var character in commandLine)
        {
            if (escaped)
            {
                builder.Append(character);
                escaped = false;
                hasToken = true;
                continue;
            }

            if (character == '\\' && quote != '\'')
            {
                escaped = true;
                continue;
            }

            if (quote != '\0')
            {
                if (character == quote)
                {
                    quote = '\0';
                }
                else
                {
                    builder.Append(character);
                }

                hasToken = true;
                continue;
            }

            if (character is '"' or '\'')
            {
                quote = character;
                hasToken = true;
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                if (hasToken)
                {
                    result.Add(builder.ToString());
                    builder.Clear();
                    hasToken = false;
                }

                continue;
            }

            builder.Append(character);
            hasToken = true;
        }

        if (hasToken)
        {
            result.Add(builder.ToString());
        }

        return result;
    }
}
