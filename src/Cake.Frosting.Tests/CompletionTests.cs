// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Xunit;

namespace Cake.Frosting.Tests;

public sealed class CompletionTests
{
    [Fact]
    public void Should_Complete_Task_Names_After_Target()
    {
        // Given
        var fixture = new CakeHostFixture();
        fixture.RegisterTask<DummyTask>();
        fixture.RegisterTask<DummyTask2>();

        // When
        var result = fixture.Run("__complete", "--line", "app --target Dum");

        // Then
        Assert.Equal(0, result);
        Assert.Contains("DummyTask", fixture.Console.Messages);
        Assert.Contains("DummyTask2", fixture.Console.Messages);
    }

    [Fact]
    public void Should_Complete_Task_Names_Only_Matching_Prefix()
    {
        // Given
        var fixture = new CakeHostFixture();
        fixture.RegisterTask<DummyTask>();
        fixture.RegisterTask<DummyTask2>();
        fixture.RegisterTask<DummyTask3>();

        // When
        var result = fixture.Run("__complete", "--line", "app --target DummyTask2");

        // Then
        Assert.Equal(0, result);
        Assert.Contains("DummyTask2", fixture.Console.Messages);
        Assert.DoesNotContain("DummyTask", fixture.Console.Messages);
        Assert.DoesNotContain("DummyTask3", fixture.Console.Messages);
    }

    [Fact]
    public void Should_Complete_Switches()
    {
        // Given
        var fixture = new CakeHostFixture();
        fixture.RegisterTask<DummyTask>();

        // When
        var result = fixture.Run("__complete", "--line", "app --target");

        // Then
        Assert.Equal(0, result);
        Assert.Contains("--target", fixture.Console.Messages);
    }
}
