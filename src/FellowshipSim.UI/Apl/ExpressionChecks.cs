using FellowshipSim.Core.APL;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Simc;

namespace FellowshipSim.UI.Apl;

public sealed class ExpressionChecks(ISimEngine engine)
{
    private readonly Dictionary<ExpressionCheckKey, Task<AplExpressionCheck?>> _checks = [];

    public Task<AplExpressionCheck?> Get(string hero, string text)
    {
        var key = new ExpressionCheckKey(hero, text);
        lock (_checks)
        {
            if (!_checks.TryGetValue(key, out var check) || check.IsFaulted || check.IsCanceled) _checks[key] = check = Start(key);
            return Load(() => check);
        }
    }

    public Task<AplExpressionCheck?> GetList(string hero, string text) => Load(() => engine.CheckActionListAsync(hero, text));

    private async Task<AplExpressionCheck?> Start(ExpressionCheckKey key) => await engine.CheckExpressionAsync(key.Hero, key.Text);

    private static async Task<AplExpressionCheck?> Load(Func<Task<AplExpressionCheck?>> check)
    {
        try
        {
            return await check();
        }
        catch (Exception exception)
        {
            return new AplExpressionCheck([], FailedCheck.Problem(exception), 0);
        }
    }
}
