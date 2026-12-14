// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Linq;
using Cake.Cli.Completion;
using Cake.Core.Diagnostics;
using Spectre.Console.Cli;
using Xunit;

namespace Cake.Cli.Tests.Unit.Completion;

public sealed class CompletionEngineTests
{
    private static CompletionEngine CreateEngine()
    {
        var options = CompletionOptionFactory.FromSettings(
            typeof(TestSettings),
            ["Build", "Clean", "Test"]);

        return new CompletionEngine(options);
    }

    [Fact]
    public void Should_Suggest_Options_Matching_Prefix()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake --de");

        // Then
        Assert.Contains("--debug", result);
        Assert.DoesNotContain("--target", result);
    }

    [Fact]
    public void Should_Suggest_All_Options_When_Line_Ends_With_Whitespace()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake ");

        // Then
        Assert.Contains("--target", result);
        Assert.Contains("--verbosity", result);
        Assert.Contains("--debug", result);
        Assert.Contains("--help", result);
    }

    [Fact]
    public void Should_Suggest_Task_Names_After_Target()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake --target C");

        // Then
        Assert.Equal(["Clean"], result);
    }

    [Fact]
    public void Should_Suggest_Task_Names_For_Short_Target()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake -t ");

        // Then
        Assert.Equal(["Build", "Clean", "Test"], result);
    }

    [Fact]
    public void Should_Suggest_Task_Names_For_Inline_Value()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake --target=Bu");

        // Then
        Assert.Equal(["Build"], result);
    }

    [Fact]
    public void Should_Suggest_Enum_Values()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake --verbosity D");

        // Then
        Assert.Equal(["Diagnostic"], result);
    }

    [Fact]
    public void Should_Suggest_Task_Names_When_Value_Is_Quoted()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake --target \"Cl");

        // Then
        Assert.Equal(["Clean"], result);
    }

    [Fact]
    public void Should_Not_Suggest_Options_For_Plain_Value()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake build");

        // Then
        Assert.Empty(result);
    }

    [Fact]
    public void Should_Use_Cursor_Position_When_Specified()
    {
        // Given
        const string commandLine = "cake --t --debug";

        // When
        var result = CreateEngine().GetCompletions(commandLine, 8);

        // Then
        Assert.Contains("--target", result);
        Assert.DoesNotContain("--debug", result);
    }

    [Theory]
    [InlineData("bash", CompletionShell.Bash)]
    [InlineData("zsh", CompletionShell.Zsh)]
    [InlineData("powershell", CompletionShell.PowerShell)]
    [InlineData("pwsh", CompletionShell.PowerShell)]
    [InlineData("fish", CompletionShell.Fish)]
    public void Should_Parse_Shell_Names(string value, CompletionShell expected)
    {
        // Given, When
        var result = CompletionScriptGenerator.TryParse(value, out var shell);

        // Then
        Assert.True(result);
        Assert.Equal(expected, shell);
    }

    [Fact]
    public void Should_Generate_Script_That_Uses_Complete_Command()
    {
        // Given, When
        var result = CompletionScriptGenerator.Generate(
            CompletionShell.Bash,
            "dotnet cake",
            ["cake", "dotnet-cake"]);

        // Then
        Assert.Contains("dotnet cake __complete", result);
        Assert.Contains("complete -o default -F __cake_complete cake dotnet-cake", result);
    }

    [Fact]
    public void Should_Generate_Fish_Script_That_Allows_File_Fallback()
    {
        // Given, When
        var result = CompletionScriptGenerator.Generate(
            CompletionShell.Fish,
            "dotnet cake",
            ["cake"]);

        // Then
        Assert.Contains("complete -c cake -a '(__cake_complete)'", result);
        Assert.DoesNotContain(" -f ", result);
    }

    [Fact]
    public void Should_Return_Empty_For_Path_Option_Value_To_Allow_Shell_Fallback()
    {
        // Given, When
        var result = CreateEngine().GetCompletions("cake -w ");

        // Then
        Assert.Empty(result);
    }

    private sealed class TestSettings : CommandSettings
    {
        [CommandOption("--target|-t <TARGET>")]
        public string[] Targets { get; set; }

        [CommandOption("--verbosity|-v <VERBOSITY>")]
        public Verbosity? Verbosity { get; set; }

        [CommandOption("--debug|-d")]
        public bool Debug { get; set; }

        [CommandOption("--working|-w <PATH>")]
        public string WorkingDirectory { get; set; }
    }
}
