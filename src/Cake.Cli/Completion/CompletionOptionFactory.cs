// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Spectre.Console.Cli;

namespace Cake.Cli.Completion;

/// <summary>
/// Creates <see cref="CompletionOption"/> instances from a command settings type.
/// </summary>
public static class CompletionOptionFactory
{
    /// <summary>
    /// Creates completion options from the properties of the specified command settings type.
    /// </summary>
    /// <param name="settingsType">The command settings type.</param>
    /// <param name="taskNames">The names of the tasks that can be used as target values.</param>
    /// <param name="includeTargetOption">Whether to add a target option if the settings type does not define one.</param>
    /// <returns>The created completion options.</returns>
    public static IReadOnlyList<CompletionOption> FromSettings(
        Type settingsType,
        IEnumerable<string> taskNames = null,
        bool includeTargetOption = false)
    {
        ArgumentNullException.ThrowIfNull(settingsType);

        var tasks = (taskNames ?? [])
            .Where(task => !string.IsNullOrWhiteSpace(task))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(task => task, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var options = new List<CompletionOption>();
        var hasTarget = false;

        foreach (var property in settingsType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            var attribute = property.GetCustomAttribute<CommandOptionAttribute>();
            if (attribute == null)
            {
                continue;
            }

            var names = attribute.LongNames
                .Select(NormalizeLongName)
                .Concat(attribute.ShortNames.Select(NormalizeShortName))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToArray();

            if (names.Length == 0)
            {
                continue;
            }

            var hasValue = property.PropertyType != typeof(bool);
            IReadOnlyList<string> values = null;

            if (hasValue)
            {
                if (IsTarget(names, property))
                {
                    values = tasks;
                    hasTarget = true;
                }
                else
                {
                    var enumType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                    if (enumType.IsEnum)
                    {
                        values = Enum.GetNames(enumType);
                    }
                }
            }

            var description = property.GetCustomAttribute<DescriptionAttribute>()?.Description;
            options.Add(new CompletionOption(names, hasValue, values, description));
        }

        if (includeTargetOption && !hasTarget)
        {
            options.Add(new CompletionOption(["--target", "-t"], true, tasks, "Target task to invoke."));
        }

        options.Add(new CompletionOption(["--help", "-h", "-?"], false, description: "Shows help."));

        return options;
    }

    private static bool IsTarget(IEnumerable<string> names, PropertyInfo property)
    {
        return names.Any(name => name.Equals("--target", StringComparison.OrdinalIgnoreCase))
            || property.Name.Equals("Targets", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeLongName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        name = name.Trim();
        return name.StartsWith("-", StringComparison.Ordinal) ? name : $"--{name}";
    }

    private static string NormalizeShortName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        name = name.Trim();
        return name.StartsWith("-", StringComparison.Ordinal) ? name : $"-{name}";
    }
}
