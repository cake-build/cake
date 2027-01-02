// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Cake.Cli.Completion;

/// <summary>
/// Represents a command line option that can be suggested by the completion engine.
/// </summary>
public sealed class CompletionOption
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CompletionOption"/> class.
    /// </summary>
    /// <param name="names">The names of the option, for example <c>--target</c> and <c>-t</c>.</param>
    /// <param name="hasValue">Whether the option expects a value.</param>
    /// <param name="values">The optional values that can be suggested for the option.</param>
    /// <param name="description">The optional description of the option.</param>
    public CompletionOption(
        IEnumerable<string> names,
        bool hasValue = false,
        IEnumerable<string> values = null,
        string description = null)
    {
        ArgumentNullException.ThrowIfNull(names);

        Names = [.. names.Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase)];
        HasValue = hasValue;
        Values = values == null
            ? []
            : [.. values.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase)];
        Description = description;
    }

    /// <summary>
    /// Gets the names of the option, for example <c>--target</c> and <c>-t</c>.
    /// </summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>
    /// Gets a value indicating whether the option expects a value.
    /// </summary>
    public bool HasValue { get; }

    /// <summary>
    /// Gets the values that can be suggested for the option.
    /// </summary>
    public IReadOnlyList<string> Values { get; }

    /// <summary>
    /// Gets the description of the option.
    /// </summary>
    public string Description { get; }
}
