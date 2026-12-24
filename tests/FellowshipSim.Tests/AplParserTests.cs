using FellowshipSim.Core.APL;
using FellowshipSim.Core.APL.Expressions;
using Superpower;

namespace FellowshipSim.Tests;

public class AplParserTests
{
    [Theory]
    [InlineData("a|b&c", "(a | (b & c))")]
    [InlineData("!a&b", "(!(a) & b)")]
    [InlineData("!-x", "!(-(x))")]
    [InlineData("x==1|x=2|x!=3", "(((x = 1) | (x = 2)) | (x != 3))")]
    public void Expression_Precedence_And_Operators(string text, string expected) =>
        Assert.Equal(expected, AplParser.ParseExpression(text).ToString());

    [Theory]
    [InlineData("party.health.pct.min<party.health.pct.avg-20", "party.health.pct.min", null, null, null)]
    [InlineData("member.role.tank&!member.is_hero", "member.role.tank", "member", null, "role.tank")]
    [InlineData("member.buff.solar_shield.remains<2", "member.buff.solar_shield.remains", "member.buff", "solar_shield", "remains")]
    public void Health_Party_And_Member_Paths_Parse_And_Format(string text, string first, string? scope, string? name, string? property)
    {
        var expression = AplParser.ParseExpression(text);
        var path = FirstPath(expression);
        Assert.Equal(first, path.PropertyPath);
        Assert.Equal(scope, path.Scope);
        Assert.Equal(name, path.Name);
        Assert.Equal(property, path.Property);
        var formatted = AplFormatter.Format(expression);
        Assert.Equal(expression.ToString(), AplParser.ParseExpression(formatted).ToString());
        Assert.Equal(formatted, AplFormatter.Format(AplParser.ParseExpression(formatted)));
    }

    private static PropertyExpression FirstPath(IAplExpression expression) => expression switch
    {
        PropertyExpression property => property,
        BinaryOpExpression binary => FirstPath(binary.Left),
        UnaryOpExpression unary => FirstPath(unary.Operand),
        GroupExpression grouping => FirstPath(grouping.Inner),
        _ => throw new InvalidOperationException(expression.ToString()),
    };

    [Theory]
    [InlineData("a+b*c", "(a + (b * c))")]
    [InlineData("a-b-c", "((a - b) - c)")]
    [InlineData("a%b%%c", "((a % b) %% c)")]
    [InlineData("-a*b", "(-(a) * b)")]
    [InlineData("a--b", "(a - -(b))")]
    [InlineData("a+1>b*2&c", "(((a + 1) > (b * 2)) & c)")]
    [InlineData("(a+b)*c", "((a + b) * c)")]
    public void Expression_Arithmetic_Precedence(string text, string expected) =>
        Assert.Equal(expected, AplParser.ParseExpression(text).ToString());

    [Theory]
    [InlineData("1+2*3", 7.0)]
    [InlineData("10-4-3", 3.0)]
    [InlineData("7%2", 3.5)]
    [InlineData("7%%3", 1.0)]
    [InlineData("5%0", 0.0)]
    [InlineData("5%%0", 0.0)]
    public void Expression_Arithmetic_Evaluates(string text, double expected) =>
        Assert.Equal(expected, AplParser.ParseExpression(text).EvaluateNumeric(null!, null!));

    [Theory]
    [InlineData("1-1", false)]
    [InlineData("1+1", true)]
    public void Expression_Arithmetic_As_Condition(string text, bool expected) =>
        Assert.Equal(expected, AplParser.ParseExpression(text).Evaluate(null!, null!));

    [Theory]
    [InlineData("a/b")]
    [InlineData("a&b c")]
    [InlineData("(a&b")]
    [InlineData("a&")]
    [InlineData("")]
    [InlineData("a@b")]
    public void Expression_Malformed_Throws(string text) =>
        Assert.Throws<ParseException>(() => AplParser.ParseExpression(text));

    [Theory]
    [InlineData("frost_bolt,if=buff.x.down", "frost_bolt,if=buff.x.down")]
    [InlineData("actions+=/cold_snap,if=x=1", "cold_snap,if=(x = 1)")]
    [InlineData("actions+=/cold_snap,line_cd=5,if=a", "cold_snap,if=a")]
    public void ActionLine_Forms(string line, string expected) =>
        Assert.Equal(expected, AplParser.ParseActionLine(line)!.ToString());

    [Theory]
    [InlineData("actions.precombat+=/snapshot_stats")]
    public void ActionLine_Snapshot_Stats_Is_Skipped(string line) =>
        Assert.Null(AplParser.ParseActionLine(line));
}
