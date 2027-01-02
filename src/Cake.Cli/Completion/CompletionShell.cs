// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Cake.Cli.Completion;

/// <summary>
/// Represents a shell that supports tab completion.
/// </summary>
public enum CompletionShell
{
    /// <summary>
    /// The Bourne Again SHell.
    /// </summary>
    Bash,

    /// <summary>
    /// The Z shell.
    /// </summary>
    Zsh,

    /// <summary>
    /// PowerShell.
    /// </summary>
    PowerShell,

    /// <summary>
    /// The friendly interactive shell.
    /// </summary>
    Fish
}
