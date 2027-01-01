// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Linq;
using Cake.Core.IO;
using Cake.Core.Tests.Fixtures;
using Cake.Testing;
using Xunit;

namespace Cake.Core.Tests.Unit.Tooling;

public sealed class ToolTests
{
    public sealed class TheRunProcessMethod
    {
        [Fact]
        public void Should_Use_Arguments_Provided_In_Tool_Settings()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.ArgumentCustomization = builder => builder.Append("--bar");

            // When
            var result = fixture.Run();

            // Then
            Assert.Equal("--foo --bar", result.Args);
        }

        [Fact]
        public void Should_Replace_Arguments_Provided_In_Tool_Settings_If_Returning_A_New_Builder()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.ArgumentCustomization = builder =>
            {
                var newBuilder = new ProcessArgumentBuilder();
                newBuilder.Append("--bar");
                return newBuilder;
            };

            // When
            var result = fixture.Run();

            // Then
            Assert.Equal("--bar", result.Args);
        }

        [Fact]
        public void Should_Replace_Arguments_Provided_In_Tool_Settings_If_Returning_A_String()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.ArgumentCustomization = builder => "--bar";

            // When
            var result = fixture.Run();

            // Then
            Assert.Equal("--bar", result.Args);
        }

        [Fact]
        public void Should_Set_Working_Directory_If_Provided_In_Tool_Settings()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.WorkingDirectory = "/Other";

            // When
            var result = fixture.Run();

            // Then
            Assert.Equal("/Other", result.Process.WorkingDirectory.FullPath);
        }

        [Fact]
        public void Should_Succeed_On_Zero_ExitCode_Without_Custom_Validation()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(0);

            // When
            var result = fixture.Run();

            // Then
            Assert.IsNotType<Exception>(result);
        }

        [Fact]
        public void Should_Throw_On_NonZero_ExitCode_Without_Custom_Validation()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            AssertEx.IsCakeException(result, "dummy: Process returned an error (exit code 11).");
        }

        [Fact]
        public void Should_Succeed_On_NonZero_ExitCode_Validated_By_Custom_Validator()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.ExitCodeValidation = ec =>
            {
                if (ec >= 10)
                {
                    throw new CakeException("UnitTest");
                }
            };
            fixture.GivenProcessExitsWithCode(7);

            // When
            var result = fixture.Run();

            // Then
            Assert.IsNotType<Exception>(result);
        }

        [Fact]
        public void Should_Throw_On_Invalid_ExitCode_Validated_By_Custom_Validator()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.ExitCodeValidation = ec =>
            {
                if (ec != 1)
                {
                    throw new CakeException("UnitTest");
                }
            };
            fixture.GivenProcessExitsWithCode(10);

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            AssertEx.IsCakeException(result, "UnitTest");
        }

        [Fact]
        public void Should_Not_Throw_On_Invalid_ExitCode_When_HandleExitCode_Returns_True()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.HandleExitCode = _ => true;
            fixture.GivenProcessExitsWithCode(10);

            // When
            var result = fixture.Run();

            // Then
            Assert.IsNotType<Exception>(result);
        }

        [Fact]
        public void Executes_PostAction()
        {
            var wasExecuted = false;

            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.PostAction = (p) => wasExecuted = true;

            fixture.GivenProcessExitsWithCode(0);

            // When
            _ = fixture.Run();

            // Then
            Assert.True(wasExecuted);
        }

        [Fact]
        public void Executes_SetupProcessSettings()
        {
            var wasExecuted = false;

            // Given
            var fixture = new DummyToolFixture();
            fixture.Settings.SetupProcessSettings = (p) => wasExecuted = true;

            fixture.GivenProcessExitsWithCode(0);

            // When
            _ = fixture.Run();

            // Then
            Assert.True(wasExecuted);
        }
    }

    public sealed class TheIncludeStandardErrorInExceptionProperty
    {
        [Fact]
        public void Should_Default()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);
            fixture.ProcessRunner.Process.SetStandardError(new[] { "First error", "Second error" });

            // In Cake 7.x and earlier versions default behavior is to not include standard error output in exceptions.
            // In Cake 8.x and susequent version, default behavior is to include standard error output in exceptions.
            var majorVersion = new CakeRuntime().CakeVersion.Major;
            var includeByDefault = majorVersion >= 8;

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            if (includeByDefault)
            {
                AssertEx.IsCakeException(
                    result,
                    $"dummy: Process returned an error (exit code 11).{Environment.NewLine}" +
                    $"Standard error:{Environment.NewLine}" +
                    $"First error{Environment.NewLine}" +
                    "Second error");
            }
            else
            {
                AssertEx.IsCakeException(result, "dummy: Process returned an error (exit code 11).");
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Should_Use_Setting(bool include)
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);
            fixture.ProcessRunner.Process.SetStandardError(new[] { "First error", "Second error" });
            fixture.Settings.IncludeStandardErrorInException = include;

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            if (include)
            {
                AssertEx.IsCakeException(
                    result,
                    $"dummy: Process returned an error (exit code 11).{Environment.NewLine}" +
                    $"Standard error:{Environment.NewLine}" +
                    $"First error{Environment.NewLine}" +
                    "Second error");
            }
            else
            {
                AssertEx.IsCakeException(result, "dummy: Process returned an error (exit code 11).");
            }
        }

        [Fact]
        public void Should_Redact_Sensitive_Data()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);
            fixture.ProcessRunner.Process.SetStandardError(new[] { "First error", "Your password is: Passw@rd" });
            fixture.Settings.IncludeStandardErrorInException = true;
            fixture.Settings.ArgumentCustomization = builder => builder.AppendSecret("Passw@rd");

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            AssertEx.IsCakeException(
                result,
                $"dummy: Process returned an error (exit code 11).{Environment.NewLine}" +
                $"Standard error:{Environment.NewLine}" +
                $"First error{Environment.NewLine}" +
                "Your password is: [REDACTED]");
        }

        [Fact]
        public void Should_Throw_Basic_Exception_When_StdErr_Is_Empty()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);
            fixture.ProcessRunner.Process.SetStandardError(Array.Empty<string>()); // Intentionally setting stderr to an empty array to simulate no error output
            fixture.Settings.IncludeStandardErrorInException = true;

            // When
            var result = Record.Exception(() => fixture.Run());

            // Then
            AssertEx.IsCakeException(result, "dummy: Process returned an error (exit code 11).");
        }

        [Fact]
        public void Should_StdErr_Still_Available_When_Process_Exits_Successfully()
        {
            // Given
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(0);
            fixture.ProcessRunner.Process.SetStandardError(new[] { "First error", "Second error" });
            fixture.Settings.IncludeStandardErrorInException = true;

            // When
            var result = fixture.Run();

            // Then
            var errors = fixture.ProcessRunner.Process.GetStandardError().ToArray();
            Assert.Equal(2, errors.Length);
        }

        [Theory]
        [InlineData(null, true, true)]    // setting null  -> uses runner (config) value
        [InlineData(false, true, false)]  // explicit false wins over config
        [InlineData(null, false, false)]
        public void Should_Fall_Back_To_Process_Runner(bool? settingValue, bool runnerValue, bool expectedValue)
        {
            var fixture = new DummyToolFixture();
            fixture.GivenProcessExitsWithCode(11);
            fixture.ProcessRunner.Process.SetStandardError(new[] { "First error" });
            fixture.ProcessRunner.IncludeStandardErrorInException = runnerValue;
            fixture.Settings.IncludeStandardErrorInException = settingValue;

            var result = Record.Exception(() => fixture.Run());

            Assert.Equal(expectedValue, result.Message.Contains("First error"));
        }
    }
}
