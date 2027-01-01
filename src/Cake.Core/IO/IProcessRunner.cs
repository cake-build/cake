// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Cake.Core.IO;

/// <summary>
/// Represents a process runner.
/// </summary>
public interface IProcessRunner
{
    /// <summary>
    /// Gets a value indicating whether standard error output is included in process exceptions.
    /// </summary>
    bool IncludeStandardErrorInException => false;

    /// <summary>
    /// Starts a process using the specified information.
    /// </summary>
    /// <param name="filePath">The file name such as an application or document with which to start the process.</param>
    /// <param name="settings">The information about the process to start.</param>
    /// <returns>A process handle.</returns>
    IProcess Start(FilePath filePath, ProcessSettings settings);
}
