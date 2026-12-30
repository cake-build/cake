using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Cake.Core.Diagnostics;
using Cake.Core.Tests.Fixtures;
using NSubstitute;
using Xunit;

namespace Cake.Core.Tests.Unit.IO;

public sealed class ProcessWrapperTests
{
    public sealed class The_StandardOutputReceived_Method
    {
        [Fact]
        public void Should_Pass_StandardOutput_Through_Handler()
        {
            // Given
            var receivedMessage = string.Empty;
            var fixture = new ProcessWrapperFixture();
            fixture.StandartOutputHandler = (s) => receivedMessage = s;
            var wrapper = fixture.CreateProcessWrapper();

            // When
            wrapper.StandardOutputReceived("message");

            // Then
            Assert.Equal("message", receivedMessage);
        }
    }

    public sealed class The_StandardErrorReceived_Method
    {
        [Fact]
        public void Should_Pass_StandardError_Through_Handler()
        {
            // Given
            var receivedMessage = string.Empty;
            var fixture = new ProcessWrapperFixture();
            fixture.StandardErrorHandler = (s) => receivedMessage = s;
            var wrapper = fixture.CreateProcessWrapper();

            // When
            wrapper.StandardErrorReceived("message");

            // Then
            Assert.Equal("message", receivedMessage);
        }
    }

    public sealed class The_GetStandardOutput_Method
    {
        [Fact]
        public void Should_Only_Return_Lines_Once_By_Default()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            var result = wrapper.GetStandardOutput();

            // When
            var first = result.ToArray();
            var second = result.ToArray();

            // Then
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Empty(second);
        }

        [Fact]
        public void Should_Return_All_Lines_Every_Time_If_Output_Is_Persisted()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            var result = wrapper.GetStandardOutput();

            // When
            var any = result.Any();
            var first = result.ToArray();
            var second = wrapper.GetStandardOutput().ToArray();

            // Then
            Assert.True(any);
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Equal(new[] { "first", "second" }, second);
        }

        [Fact]
        public void Should_Return_Lines_While_Process_Is_Running_If_Output_Is_Persisted()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            using var enumerator = wrapper.GetStandardOutput().GetEnumerator();

            // When
            wrapper.StandardOutputReceived("first");
            enumerator.MoveNext();
            var first = enumerator.Current;
            wrapper.StandardOutputReceived("second");
            enumerator.MoveNext();
            var second = enumerator.Current;

            // Then
            Assert.Equal("first", first);
            Assert.Equal("second", second);
        }

        [Fact]
        public void Should_Log_Each_Line_Once_If_Output_Is_Persisted()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            fixture.Log.Verbosity.Returns(Verbosity.Diagnostic);
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            var result = wrapper.GetStandardOutput();

            // When
            _ = result.Any();
            _ = result.ToArray();
            _ = result.ToArray();

            // Then
            fixture.Log.Received(2).Write(Verbosity.Diagnostic, LogLevel.Debug, "{0}", Arg.Any<object[]>());
        }
    }

    public sealed class The_GetStandardError_Method
    {
        [Fact]
        public void Should_Only_Return_Lines_Once_By_Default()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardErrorReceived("first");
            wrapper.StandardErrorReceived("second");
            var result = wrapper.GetStandardError();

            // When
            var first = result.ToArray();
            var second = result.ToArray();

            // Then
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Empty(second);
        }

        [Fact]
        public void Should_Return_All_Lines_Every_Time_If_Output_Is_Persisted()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardErrorReceived("first");
            wrapper.StandardErrorReceived("second");
            var result = wrapper.GetStandardError();

            // When
            var any = result.Any();
            var first = result.ToArray();
            var second = wrapper.GetStandardError().ToArray();

            // Then
            Assert.True(any);
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Equal(new[] { "first", "second" }, second);
        }

        [Fact]
        public void Should_Return_Lines_While_Process_Is_Running_If_Output_Is_Persisted()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            using var enumerator = wrapper.GetStandardError().GetEnumerator();

            // When
            wrapper.StandardErrorReceived("first");
            enumerator.MoveNext();
            var first = enumerator.Current;
            wrapper.StandardErrorReceived("second");
            enumerator.MoveNext();
            var second = enumerator.Current;

            // Then
            Assert.Equal("first", first);
            Assert.Equal("second", second);
        }

        [Fact]
        public void Should_Log_Each_Line_Once_If_Output_Is_Persisted()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            fixture.Log.Verbosity.Returns(Verbosity.Diagnostic);
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardErrorReceived("first");
            wrapper.StandardErrorReceived("second");
            var result = wrapper.GetStandardError();

            // When
            _ = result.Any();
            _ = result.ToArray();
            _ = result.ToArray();

            // Then
            fixture.Log.Received(2).Write(Verbosity.Diagnostic, LogLevel.Debug, "{0}", Arg.Any<object[]>());
        }
    }

    public sealed class The_Persisted_Output
    {
        private static readonly TimeSpan Guard = TimeSpan.FromSeconds(10);

        [Fact]
        public async Task Should_Stop_Enumerating_Standard_Output_On_End_Of_Stream()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            wrapper.StandardOutputReceived(null);

            // When
            var task = Task.Run(() => wrapper.GetStandardOutput().ToArray(), TestContext.Current.CancellationToken);

            // Then
            var result = await task.WaitAsync(Guard, TestContext.Current.CancellationToken);
            Assert.Equal(new[] { "first", "second" }, result);
            Assert.Equal(new[] { "first", "second" }, wrapper.GetStandardOutput().ToArray());
        }

        [Fact]
        public async Task Should_Stop_Enumerating_Standard_Error_On_End_Of_Stream()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardErrorReceived("first");
            wrapper.StandardErrorReceived("second");
            wrapper.StandardErrorReceived(null);

            // When
            var task = Task.Run(() => wrapper.GetStandardError().ToArray(), TestContext.Current.CancellationToken);

            // Then
            var result = await task.WaitAsync(Guard, TestContext.Current.CancellationToken);
            Assert.Equal(new[] { "first", "second" }, result);
        }

        [Fact]
        public async Task Should_Wake_Blocked_Standard_Output_Reader_When_Line_Is_Added()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            var reader = Task.Run(() => wrapper.GetStandardOutput().First(), TestContext.Current.CancellationToken);

            // When
            await Task.Delay(250, TestContext.Current.CancellationToken); // let the reader block
            wrapper.StandardOutputReceived("late");

            // Then
            var result = await reader.WaitAsync(Guard, TestContext.Current.CancellationToken);
            Assert.Equal("late", result);
        }

        [Fact]
        public async Task Should_Wake_Blocked_Standard_Error_Reader_When_Line_Is_Added()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            var reader = Task.Run(() => wrapper.GetStandardError().First(), TestContext.Current.CancellationToken);

            // When
            await Task.Delay(250, TestContext.Current.CancellationToken); // let the reader block
            wrapper.StandardErrorReceived("late");

            // Then
            var result = await reader.WaitAsync(Guard, TestContext.Current.CancellationToken);
            Assert.Equal("late", result);
        }

        [Fact]
        public void Should_Log_Persisted_Standard_Output_Lines_When_Received()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var logged = CaptureDebugLog(fixture);
            var wrapper = fixture.CreateProcessWrapper();

            // When
            wrapper.StandardOutputReceived("a");
            wrapper.StandardOutputReceived("b");
            var beforeRead = logged.ToArray();
            _ = wrapper.GetStandardOutput().ToArray();
            _ = wrapper.GetStandardOutput().ToArray();

            // Then
            Assert.Equal(new[] { "a", "b" }, beforeRead);
            Assert.Equal(new[] { "a", "b" }, logged);
        }

        [Fact]
        public void Should_Log_Persisted_Standard_Error_Lines_When_Received()
        {
            // Given
            using var process = StartExitedProcess();
            var fixture = new ProcessWrapperFixture { Process = process, PersistOutput = true };
            var logged = CaptureDebugLog(fixture);
            var wrapper = fixture.CreateProcessWrapper();

            // When
            wrapper.StandardErrorReceived("a");
            wrapper.StandardErrorReceived("b");
            var beforeRead = logged.ToArray();
            _ = wrapper.GetStandardError().ToArray();
            _ = wrapper.GetStandardError().ToArray();

            // Then
            Assert.Equal(new[] { "a", "b" }, beforeRead);
            Assert.Equal(new[] { "a", "b" }, logged);
        }

        [Fact]
        public void Should_Still_Invoke_Handler_With_Null_On_End_Of_Stream()
        {
            // Given
            using var process = Process.GetCurrentProcess();
            var handlerSawNull = false;
            var fixture = new ProcessWrapperFixture
            {
                Process = process,
                PersistOutput = true,
                StandartOutputHandler = output =>
                {
                    handlerSawNull |= output == null;
                    return output;
                }
            };
            var wrapper = fixture.CreateProcessWrapper();

            // When
            wrapper.StandardOutputReceived(null);

            // Then
            Assert.True(handlerSawNull);
        }
    }

    public sealed class The_Dispose_Method
    {
        [Fact]
        public void Should_Return_Persisted_Lines_After_Dispose()
        {
            // Given
            var fixture = new ProcessWrapperFixture { Process = Process.GetCurrentProcess(), PersistOutput = true };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            var result = wrapper.GetStandardOutput();

            // When
            wrapper.Dispose();
            var first = result.ToArray();
            var second = result.ToArray();

            // Then
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Equal(new[] { "first", "second" }, second);
        }

        [Fact]
        public void Should_Return_Queued_Lines_After_Dispose()
        {
            // Given
            var fixture = new ProcessWrapperFixture { Process = Process.GetCurrentProcess() };
            var wrapper = fixture.CreateProcessWrapper();
            wrapper.StandardOutputReceived("first");
            wrapper.StandardOutputReceived("second");
            var result = wrapper.GetStandardOutput();

            // When
            wrapper.Dispose();
            var first = result.ToArray();
            var second = result.ToArray();

            // Then
            Assert.Equal(new[] { "first", "second" }, first);
            Assert.Empty(second);
        }
    }

    private static List<string> CaptureDebugLog(ProcessWrapperFixture fixture)
    {
        var logged = new List<string>();
        fixture.FilterOutput = line => line;
        fixture.FilterError = line => line;
        fixture.Log.Verbosity.Returns(Verbosity.Diagnostic);
        fixture.Log
            .When(log => log.Write(Verbosity.Diagnostic, LogLevel.Debug, "{0}", Arg.Any<object[]>()))
            .Do(call => logged.Add((string)call.ArgAt<object[]>(3)[0]));
        return logged;
    }

    private static Process StartExitedProcess()
    {
        var process = Process.Start(new ProcessStartInfo("dotnet", "--version")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true
        });
        process.WaitForExit();
        return process;
    }
}
