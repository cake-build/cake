// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Cake.Core.IO;
using Xunit;

namespace Cake.Core.Tests.Unit.IO;

public sealed class ProcessSettingsTests
{
    public sealed class ExtensionMethods
    {
        [Theory]
        [InlineData("Hello World", "Hello World")]
        [InlineData("", "")]
        [InlineData(" \t ", " \t ")]
        [InlineData(null, "")]
        public void Should_Return_Settings_With_Correct_Arguments(string value, string expected)
        {
            var settings = new ProcessSettings().WithArguments(args => { args.Append(value); });

            Assert.Equal(expected, settings.Arguments.Render());
        }

        [Theory]
        [InlineData("C:/Test.zip", "C:/Test.zip")]
        [InlineData("../Test.zip", "../Test.zip")]
        public void Should_Return_Settings_With_Correct_Directory(string value, string expected)
        {
            var settings = new ProcessSettings().UseWorkingDirectory(value);

            Assert.Equal(expected, settings.WorkingDirectory.FullPath);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_StandardOutput(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetRedirectStandardOutput(value);

            Assert.Equal(expected, settings.RedirectStandardOutput);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_StandardError(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetRedirectStandardError(value);

            Assert.Equal(expected, settings.RedirectStandardError);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_PersistOutput(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetPersistOutput(value);

            Assert.Equal(expected, settings.PersistOutput);
        }

        [Fact]
        public void Should_Default_PersistOutput_To_Null()
        {
            var settings = new ProcessSettings();

            Assert.Null(settings.PersistOutput);
        }

        [Theory]
        [InlineData("Console.WriteLine();", "Console.WriteLine();")]
        [InlineData("", "")]
        public void Should_Return_Settings_With_Correct_StandardInput(string value, string expected)
        {
            var settings = new ProcessSettings().SetStandardInput(value);

            Assert.Equal((ProcessStandardInput)expected, settings.StandardInput);
        }

        [Fact]
        public void Should_Return_Settings_With_Null_StandardInput()
        {
            var settings = new ProcessSettings().SetStandardInput((string)null);

            Assert.Null(settings.StandardInput);
        }

        [Fact]
        public void Should_Return_Settings_With_Utf8_Literal_StandardInput()
        {
            var settings = new ProcessSettings
            {
                StandardInput = """
                    Hello
                    """u8
            };

            Assert.Equal((ProcessStandardInput)"""
                Hello
                """u8, settings.StandardInput);
        }

        [Fact]
        public void Should_Return_Settings_With_Binary_StandardInput()
        {
            var payload = new byte[] { 0x00, 0x01, 0xFF };
            var settings = new ProcessSettings().SetStandardInput(payload);

            Assert.Equal((ProcessStandardInput)payload, settings.StandardInput);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(5000, 5000)]
        [InlineData(15000, 15000)]
        public void Should_Return_Settings_With_Correct_Timeout(int value, int expected)
        {
            var settings = new ProcessSettings().SetTimeout(value);

            Assert.Equal(expected, settings.Timeout);
        }

#if NET11_0_OR_GREATER
        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_KillOnParentExit(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetKillOnParentExit(value);

            Assert.Equal(expected, settings.KillOnParentExit);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_StartDetached(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetStartDetached(value);

            Assert.Equal(expected, settings.StartDetached);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_RestrictInheritedHandles(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetRestrictInheritedHandles(value);

            Assert.Equal(expected, settings.RestrictInheritedHandles);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_DiscardStandardOutput(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetDiscardStandardOutput(value);

            Assert.Equal(expected, settings.DiscardStandardOutput);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void Should_Return_Settings_With_Correct_DiscardStandardError(bool value, bool expected)
        {
            var settings = new ProcessSettings().SetDiscardStandardError(value);

            Assert.Equal(expected, settings.DiscardStandardError);
        }
#endif
    }
}
