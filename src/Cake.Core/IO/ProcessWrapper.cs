// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using Cake.Core.Diagnostics;

namespace Cake.Core.IO;

internal sealed partial class ProcessWrapper : IProcess
{
    private readonly Process _process;
    private readonly ICakeLog _log;
    private readonly Func<string, string> _filterError;
    private readonly Func<string, string> _filterOutput;
    private readonly ConcurrentQueue<string> _consoleErrorQueue;
    private readonly ConcurrentQueue<string> _consoleOutputQueue;
    private readonly Func<string, string> _standardOutputHandler;
    private readonly Func<string, string> _standardErrorHandler;
    private readonly PersistedOutput _persistedError;
    private readonly PersistedOutput _persistedOutput;
    private volatile bool _disposed;

    public ProcessWrapper(Process process, ICakeLog log, Func<string, string> filterOutput, Func<string, string> standardOutputHandler,
        Func<string, string> filterError, Func<string, string> standardErrorHandler, bool persistOutput = false)
    {
        _process = process;
        _log = log;
        _filterOutput = filterOutput ?? (source => "[REDACTED]");
        _consoleOutputQueue = new ConcurrentQueue<string>();
        _standardOutputHandler = standardOutputHandler ?? (output => output);
        _filterError = filterError ?? (source => "[REDACTED]");
        _consoleErrorQueue = new ConcurrentQueue<string>();
        _standardErrorHandler = standardErrorHandler ?? (output => output);

        if (persistOutput)
        {
            _persistedError = new PersistedOutput();
            _persistedOutput = new PersistedOutput();
        }
    }

    public void WaitForExit()
    {
        _process.WaitForExit();
    }

    public bool WaitForExit(int milliseconds)
    {
        if (_process.WaitForExit(milliseconds))
        {
            return true;
        }
        _process.Refresh();
        if (!_process.HasExited)
        {
            _process.Kill();
        }
        return false;
    }

    public int GetExitCode()
    {
        return _process.ExitCode;
    }

    internal void StandardErrorReceived(string standardError)
    {
        Receive(standardError, _standardErrorHandler, _filterError, _persistedError, _consoleErrorQueue);
    }

    public IEnumerable<string> GetStandardError()
    {
        return _persistedError != null
            ? ReadPersisted(_persistedError)
            : ReadQueue(_consoleErrorQueue, _filterError);
    }

    internal void StandardOutputReceived(string standardOutput)
    {
        Receive(standardOutput, _standardOutputHandler, _filterOutput, _persistedOutput, _consoleOutputQueue);
    }

    public IEnumerable<string> GetStandardOutput()
    {
        return _persistedOutput != null
            ? ReadPersisted(_persistedOutput)
            : ReadQueue(_consoleOutputQueue, _filterOutput);
    }

    public void Kill()
    {
        _process.Kill();
        _process.WaitForExit();
    }

    public void Dispose()
    {
        // Wake any reader blocked waiting for persisted output.
        _persistedOutput?.Complete();
        _persistedError?.Complete();

        // Readers treat a disposed process as exited, so already received output stays readable.
        _disposed = true;
        _process.Dispose();
    }

    private bool HasExited()
    {
        if (_disposed)
        {
            return true;
        }

        try
        {
            return _process.HasExited;
        }
        catch (InvalidOperationException) when (_disposed)
        {
            // Disposed between the check and the call.
            return true;
        }
    }

    private void Receive(string data, Func<string, string> handler, Func<string, string> filter, PersistedOutput persisted, ConcurrentQueue<string> queue)
    {
        var redirected = handler(data);

        if (redirected != null)
        {
            if (persisted != null)
            {
                // Persisted lines can be enumerated many times, so log each one once, when it arrives.
                _log.Debug(log => log("{0}", filter(redirected)));
                persisted.Add(redirected);
            }
            else
            {
                queue.Enqueue(redirected);
            }
        }

        // Null data signals end of stream.
        if (data == null)
        {
            persisted?.Complete();
        }
    }

    private IEnumerable<string> ReadQueue(ConcurrentQueue<string> queue, Func<string, string> filter)
    {
        while (!queue.IsEmpty || !HasExited())
        {
            if (!queue.TryDequeue(out var line))
            {
                continue;
            }
            _log.Debug(log => log("{0}", filter(line)));
            yield return line;
        }
    }
}
