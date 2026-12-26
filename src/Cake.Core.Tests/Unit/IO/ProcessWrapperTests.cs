using System.Diagnostics;
using System.Linq;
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
