// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Threading;

namespace Cake.Core.IO;

internal sealed partial class ProcessWrapper
{
    private IEnumerable<string> ReadPersisted(PersistedOutput output)
    {
        const int PollMilliseconds = 100;
        var index = 0;
        while (true)
        {
            // Sample exit state before reading, so lines added before exit are never missed.
            var exited = HasExited();

            switch (output.TryRead(index, exited ? 0 : PollMilliseconds, out var line))
            {
                case ReadResult.Line:
                    index++;
                    yield return line;
                    break;

                case ReadResult.Completed:
                case ReadResult.Timeout when exited:
                    yield break;
            }
        }
    }

    private enum ReadResult
    {
        Line,
        Timeout,
        Completed
    }

    /// <summary>
    /// Thread-safe store that keeps received lines, so they can be enumerated more than once.
    /// </summary>
    private sealed class PersistedOutput
    {
        private readonly object _lock = new();
        private readonly List<string> _lines = [];
        private bool _completed;

        public void Add(string line)
        {
            lock (_lock)
            {
                _lines.Add(line);
                Monitor.PulseAll(_lock);
            }
        }

        public void Complete()
        {
            lock (_lock)
            {
                _completed = true;
                Monitor.PulseAll(_lock);
            }
        }

        public ReadResult TryRead(int index, int millisecondsTimeout, out string line)
        {
            lock (_lock)
            {
                if (index >= _lines.Count && !_completed && millisecondsTimeout > 0)
                {
                    // Releases the lock while waiting; woken by Add/Complete or the timeout.
                    Monitor.Wait(_lock, millisecondsTimeout);
                }

                if (index < _lines.Count)
                {
                    line = _lines[index];
                    return ReadResult.Line;
                }

                line = null;
                return _completed ? ReadResult.Completed : ReadResult.Timeout;
            }
        }
    }
}
