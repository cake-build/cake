// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Cake.Common.Build.Bitrise;
using Cake.Common.Tests.Fixtures.Build;
using Cake.Core;
using Cake.Core.IO;
using NSubstitute;

namespace Cake.Common.Tests.Unit.Build.Bitrise;

public sealed class BitriseProviderTests
{
    public sealed class TheConstructor
    {
        [Fact]
        public void Should_Throw_If_Environment_Is_Null()
        {
            // Given, When
            var processRunner = Substitute.For<IProcessRunner>();
            var environment = Substitute.For<ICakeEnvironment>();
            var result = Record.Exception(() => new BitriseProvider(environment, null));

            // Then
            AssertEx.IsArgumentNullException(result, "processRunner");
        }

        [Fact]
        public void Should_Throw_If_Process_Runner_Is_Null()
        {
            // Given, When
            var environment = Substitute.For<ICakeEnvironment>();
            var result = Record.Exception(() => new BitriseProvider(environment, null));

            // Then
            AssertEx.IsArgumentNullException(result, "processRunner");
        }
    }

    public sealed class TheIsRunningOnBitriseProperty
    {
        [Fact]
        public void Should_Return_True_If_Running_On_Bitrise()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            fixture.IsRunningOnBitrise();
            var bitrise = fixture.CreateBitriseService();

            // When
            var result = bitrise.IsRunningOnBitrise;

            // Then
            Assert.True(result);
        }

        [Fact]
        public void Should_Return_False_If_Not_Running_On_Bitrise()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            var bitrise = fixture.CreateBitriseService();

            // When
            var result = bitrise.IsRunningOnBitrise;

            // Then
            Assert.False(result);
        }
    }

    public sealed class TheEnvironmentProperty
    {
        [Fact]
        public void Should_Return_Non_Null_Reference()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            var bitrise = fixture.CreateBitriseService();

            // When
            var result = bitrise.Environment;

            // Then
            Assert.NotNull(result);
        }
    }

    public sealed class TheSetEnvironmentStringMethod
    {
        [Fact]
        public void Should_set_environment_variable()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            var bitrise = fixture.CreateBitriseService();

            // When
            bitrise.SetEnvironmentString("foo", "bar");

            // Then
            fixture.ProcessRunner.Received(1).Start(
                Arg.Is<FilePath>(p => p.FullPath == "envman"),
                Arg.Is<ProcessSettings>(p => p.Arguments.Render() == "add --key foo --value \"bar\""));
        }
    }

    public sealed class StdErr
    {
        [Fact]
        public void envman_returns_non_zero_exit_code_without_details()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            var process = Substitute.For<IProcess>();
            process.GetExitCode().Returns(1234);
            process.GetStandardError().Returns(Array.Empty<string>());
            fixture.ProcessRunner.Start(Arg.Any<FilePath>(), Arg.Any<ProcessSettings>()).Returns(process);
            var bitrise = fixture.CreateBitriseService();

            // When
            var result = Record.Exception(() => bitrise.SetEnvironmentString("MY_KEY", "my value"));

            // Then
            AssertEx.IsCakeException(result, "BitriseProvider SetEnvironmentString failed (1234).");
            fixture.ProcessRunner.Received(1).Start(
                Arg.Is<FilePath>(p => p.FullPath == "envman"),
                Arg.Is<ProcessSettings>(p => p.RedirectStandardError));
        }

        [Fact]
        public void envman_returns_non_zero_exit_code_with_details()
        {
            // Given
            var fixture = new BitriseFixture();
            fixture.ProcessRunner = Substitute.For<IProcessRunner>();
            var process = Substitute.For<IProcess>();
            process.GetExitCode().Returns(1234);
            process.GetStandardError().Returns(new[] { "First error", "Second error" });
            fixture.ProcessRunner.Start(Arg.Any<FilePath>(), Arg.Any<ProcessSettings>()).Returns(process);
            var bitrise = fixture.CreateBitriseService();

            // When
            var result = Record.Exception(() => bitrise.SetEnvironmentString("MY_KEY", "my value"));

            // Then
            AssertEx.IsCakeException(result, $"BitriseProvider SetEnvironmentString failed (1234).{System.Environment.NewLine}Bitrise provided the following details:{System.Environment.NewLine}First error{System.Environment.NewLine}Second error");
            fixture.ProcessRunner.Received(1).Start(
                Arg.Is<FilePath>(p => p.FullPath == "envman"),
                Arg.Is<ProcessSettings>(p => p.RedirectStandardError));
        }
    }
}
