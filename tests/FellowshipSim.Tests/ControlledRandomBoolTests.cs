using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class ControlledRandomBoolTests
{
    private static readonly ProcKey Key = ProcKey.Of("controlled_random_bool_test");

    private static List<double> Chances(IEnumerable<double> rolls, Func<int, bool> procs)
    {
        var fight = StepFights.Tariq();
        var roll = 0;
        var forced = fight.ForceProcs(key => key == Key ? procs(++roll) : null);
        var random = new ControlledRandomBool();
        foreach (var chance in rolls) random.Roll(fight.Context, Key, chance);
        return forced.ChancesOf(Key);
    }

    [Theory]
    [InlineData(0.05, 0.9960795)]
    [InlineData(0.06, 0.99435335)]
    [InlineData(0.1, 0.9843581)]
    [InlineData(0.15, 0.9649663)]
    [InlineData(0.1667, 0.9551357)]
    [InlineData(0.2, 0.9381754)]
    [InlineData(0.25, 0.9042456)]
    [InlineData(0.3, 0.86363286)]
    [InlineData(0.33, 0.83619034)]
    [InlineData(0.35, 0.81675345)]
    [InlineData(0.5, 0.64523506)]
    [InlineData(0.99, 0.010095097)]
    public void The_Nth_Roll_Misses_By_The_Nth_Power_Of_The_Binarys_Factor_And_A_Success_Resets_It(double chance, double factor)
    {
        var chances = Chances(Enumerable.Repeat(chance, 4), roll => roll == 3);

        Assert.Equal([1 - factor, 1 - factor * factor, 1 - factor * factor * factor, 1 - factor], chances, (a, b) => Math.Abs(a - b) < 1e-6);
    }

    [Fact]
    public void A_Changed_Chance_Keeps_The_Miss_Chance_By_The_Binary()
    {
        var chances = Chances([0.35, 0.3], _ => false);

        Assert.Equal(1 - 0.81675345 * 0.86363286, chances[1], 1e-6);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-8)]
    public void A_Chance_Of_0_Has_No_Roll_By_The_Binary(double chance)
    {
        var chances = Chances([0.35, chance, 0.35], _ => false);

        Assert.Equal([1 - 0.81675345, 1 - 0.81675345 * 0.81675345], chances, (a, b) => Math.Abs(a - b) < 1e-6);
    }

    [Fact]
    public void A_First_Roll_At_1_Always_Succeeds_And_A_Later_Change_To_1_Has_The_Row_Of_99_By_The_Binary()
    {
        Assert.Equal([1.0], Chances([1.0], _ => true));
        Assert.Equal(1 - 0.81675345 * 0.010095097, Chances([0.35, 1.0], _ => false)[1], 1e-6);
    }
}
