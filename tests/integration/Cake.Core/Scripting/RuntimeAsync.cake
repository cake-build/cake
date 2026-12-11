#load "./../../utilities/xunit.cake"

#if NET11_0_OR_GREATER
Task("Cake.Core.Scripting.RuntimeAsync.Await")
    .Does(async () =>
{
    await System.Threading.Tasks.Task.Yield();
    Assert.True(true);
});
#endif

//////////////////////////////////////////////////////////////////////////////

Task("Cake.Core.Scripting.RuntimeAsync")
#if NET11_0_OR_GREATER
    .IsDependentOn("Cake.Core.Scripting.RuntimeAsync.Await")
#endif
    ;
