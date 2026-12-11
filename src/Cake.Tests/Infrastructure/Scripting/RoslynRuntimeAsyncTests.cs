using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Xunit;

namespace Cake.Tests.Infrastructure.Scripting;

public sealed class RoslynRuntimeAsyncTests
{
    [Fact]
    public async Task Async_script_submission_completes_with_compiler_state_machines()
    {
        var script = CSharpScript.Create(
            "await System.Threading.Tasks.Task.Yield();",
            ScriptOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15));

        var exception = await Record.ExceptionAsync(() => script.RunAsync(cancellationToken: TestContext.Current.CancellationToken));

        Assert.Null(exception);
    }

#if NET11_0_OR_GREATER
    [Fact]
    public async Task Runtime_async_script_submission_still_throws_on_completion()
    {
        var options = WithRuntimeAsync(ScriptOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15));
        var script = CSharpScript.Create(
            "await System.Threading.Tasks.Task.Yield();",
            options);

        var exception = await Record.ExceptionAsync(() => script.RunAsync(cancellationToken: TestContext.Current.CancellationToken));

        // Roslyn 5.12.0 still throws when a runtime-async script submission completes
        // (same NullReferenceException as 5.9.0). Keep Cake scripts on compiler state machines
        // until this is fixed and ScriptOptions exposes a supported parse-features API.
        Assert.IsType<NullReferenceException>(exception);
    }

    [Fact]
    public void Runtime_async_script_emit_does_not_generate_state_machine()
    {
        var options = WithRuntimeAsync(ScriptOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15));
        var script = CSharpScript.Create(
            "await System.Threading.Tasks.Task.Yield();",
            options);
        var compilation = script.GetCompilation();
        using var stream = new System.IO.MemoryStream();
        var emitResult = compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(emitResult.Success);
        stream.Position = 0;
        var assembly = Assembly.Load(stream.ToArray());
        var submission = assembly.GetType("Submission#0");
        Assert.NotNull(submission);
        Assert.Empty(submission.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic));
        var factory = submission.GetMethod("<Factory>", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(factory);
        Assert.Null(factory.GetCustomAttribute<AsyncStateMachineAttribute>());
    }

    private static ScriptOptions WithRuntimeAsync(ScriptOptions options)
    {
        var parseOptionsProperty = typeof(ScriptOptions).GetProperty(
            "ParseOptions",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(parseOptionsProperty);

        var parseOptions = parseOptionsProperty.GetValue(options) as CSharpParseOptions
            ?? CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp15);

        parseOptions = parseOptions.WithFeatures(
        [
            new KeyValuePair<string, string>("runtime-async", "on")
        ]);

        var withParseOptions = typeof(ScriptOptions).GetMethod(
            "WithParseOptions",
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(ParseOptions)],
            null);
        Assert.NotNull(withParseOptions);

        return (ScriptOptions)withParseOptions.Invoke(options, [parseOptions]);
    }
#endif
}
