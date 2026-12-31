using System.Reflection;
using FellowshipSim.Core.APL;
using FellowshipSim.Engine;
using FellowshipSim.UI.Apl;

namespace FellowshipSim.Tests.Apl.Editor;

public class ExpressionChecksTests
{
    private const string Failure = "The check failed with SimEngineException: no answer";

    [Fact]
    public async Task A_Failed_Check_Is_An_Error_At_The_Start_And_Runs_Again()
    {
        var engine = DispatchProxy.Create<ISimEngine, FirstCallFails>();
        var checks = new ExpressionChecks(engine);

        var failed = (await checks.Get("Rime", "1"))!;
        Assert.Equal(Failure, failed.Error);
        Assert.Equal(0, failed.ErrorStart);
        Assert.Empty(failed.Tokens);

        var passed = await checks.Get("Rime", "1");
        Assert.Null(passed!.Error);
        Assert.Same(passed, await checks.Get("Rime", "1"));
    }

    [Fact]
    public async Task A_Failed_List_Check_Is_An_Error_At_The_Start()
    {
        var checks = new ExpressionChecks(DispatchProxy.Create<ISimEngine, FirstCallFails>());

        Assert.Equal(Failure, (await checks.GetList("Rime", "actions+=/frost_bolt"))!.Error);
    }

    public class FirstCallFails : DispatchProxy
    {
        private bool _failed;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (_failed) return Task.FromResult<AplExpressionCheck?>(new AplExpressionCheck([], null, null));
            _failed = true;
            throw new SimEngineException("no answer");
        }
    }
}
