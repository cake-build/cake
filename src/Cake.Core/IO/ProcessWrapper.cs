// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using Cake.Core.Diagnostics;

namespace Cake.Core.IO;

internal sealed class ProcessWrapper : IProcess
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
        var redirectedError = _standardErrorHandler(standardError);

        if (redirectedError == null)
        {
            return;
        }

        if (_persistedError != null)
        {
            _persistedError.Add(redirectedError);
        }
        else
        {
            _consoleErrorQueue.Enqueue(redirectedError);
        }
    }

    public IEnumerable<string> GetStandardError()
    {
        if (_persistedError != null)
        {
            foreach (var persistedLine in ReadPersisted(_persistedError, _filterError))
            {
                yield return persistedLine;
            }
            yield break;
        }

        while (!_consoleErrorQueue.IsEmpty || !_process.HasExited)
        {
            string line;
            if (!_consoleErrorQueue.TryDequeue(out line))
            {
                continue;
            }
            _log.Debug(log => log("{0}", _filterError(line)));
            yield return line;
        }
    }

    internal void StandardOutputReceived(string standardOutput)
    {
        var redirectedOutput = _standardOutputHandler(standardOutput);

        if (redirectedOutput == null)
        {
            return;
        }

        if (_persistedOutput != null)
        {
            _persistedOutput.Add(redirectedOutput);
        }
        else
        {
            _consoleOutputQueue.Enqueue(redirectedOutput);
        }
    }

    public IEnumerable<string> GetStandardOutput()
    {
        if (_persistedOutput != null)
        {
            foreach (var persistedLine in ReadPersisted(_persistedOutput, _filterOutput))
            {
                yield return persistedLine;
            }
            yield break;
        }

        while (!_consoleOutputQueue.IsEmpty || !_process.HasExited)
        {
            string line;
            if (!_consoleOutputQueue.TryDequeue(out line))
            {
                continue;
            }
            _log.Debug(log => log("{0}", _filterOutput(line)));
            yield return line;
        }
    }

    public void Kill()
    {
        _process.Kill();
        _process.WaitForExit();
    }

    public void Dispose()
    {
        _process.Dispose();
    }

    private IEnumerable<string> ReadPersisted(PersistedOutput output, Func<string, string> filter)
    {
        var index = 0;
        while (output.Count > index || !_process.HasExited)
        {
            if (!output.TryRead(index, out var line, out var firstRead))
            {
                continue;
            }

            index++;

            // Persisted lines can be enumerated more than once, but should only be logged once.
            if (firstRead)
            {
                _log.Debug(log => log("{0}", filter(line)));
            }

            yield return line;
        }
    }

    /// <summary>
    /// Thread-safe store that keeps received lines, so they can be enumerated more than once.
    /// </summary>
    private sealed class PersistedOutput
    {
        private readonly List<string> _lines = new List<string>();
        private int _readCount;

        public int Count
        {
            get
            {
                lock (_lines)
                {
                    return _lines.Count;
                }
            }
        }

        public void Add(string line)
        {
            lock (_lines)
            {
                _lines.Add(line);
            }
        }

        public bool TryRead(int index, out string line, out bool firstRead)
        {
            lock (_lines)
            {
                if (index >= _lines.Count)
                {
                    line = null;
                    firstRead = false;
                    return false;
                }

                line = _lines[index];
                firstRead = index == _readCount;
                if (firstRead)
                {
                    _readCount++;
                }

                return true;
            }
        }
    }
}
