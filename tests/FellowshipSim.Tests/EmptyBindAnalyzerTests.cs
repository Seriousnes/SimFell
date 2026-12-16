using System.Collections.Immutable;
using FellowshipSim.Core.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FellowshipSim.Tests;

public class EmptyBindAnalyzerTests
{
    private const string Hooks = """
        public class Hero { public int Level; }
        public abstract class Talent { public abstract void Bind(Hero hero); }
        public interface IBound { void Bind(Hero hero); }
        """;

    [Fact]
    public void An_Empty_Override_Is_An_Error()
    {
        var diagnostics = Analyze("public class Quiet : Talent { public override void Bind(Hero hero) { } }");
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EmptyBindAnalyzer.EmptyBindId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void An_Override_Of_Only_Empty_Statements_And_Return_Is_An_Error()
    {
        var diagnostics = Analyze("public class Quiet : Talent { public override void Bind(Hero hero) { ; return; } }");
        Assert.Equal(EmptyBindAnalyzer.EmptyBindId, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void A_Discard_Expression_Body_Is_An_Error()
    {
        var diagnostics = Analyze("public class Quiet : Talent { public override void Bind(Hero hero) => _ = hero; }");
        Assert.Equal(EmptyBindAnalyzer.EmptyBindId, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void An_Empty_Interface_Bind_Is_An_Error()
    {
        var diagnostics = Analyze("public class Quiet : IBound { public void Bind(Hero hero) { } }");
        Assert.Equal(EmptyBindAnalyzer.EmptyBindId, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void An_Empty_Virtual_Default_And_Each_Class_Inheriting_It_Are_Errors()
    {
        var diagnostics = Analyze("""
            public abstract class Enchant : Talent { public override void Bind(Hero hero) { } }
            public class Stag : Enchant { public const double Multiplier = 0.88; }
            public class Dragon : Enchant { public override void Bind(Hero hero) => hero.Level++; }
            """);
        Assert.Equal(2, diagnostics.Length);
        Assert.Contains(diagnostics, d => d.Id == EmptyBindAnalyzer.EmptyBindId && d.GetMessage().StartsWith("Enchant.Bind"));
        Assert.Contains(diagnostics, d => d.Id == EmptyBindAnalyzer.InheritedEmptyBindId && d.GetMessage().StartsWith("Stag "));
    }

    [Fact]
    public void An_Empty_Virtual_Bind_Is_An_Error()
    {
        var diagnostics = Analyze("""
            public abstract class Affix { public virtual void Bind(Hero hero) { } }
            public class Warpstones : Affix { public override void Bind(Hero hero) => hero.Level++; }
            """);
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EmptyBindAnalyzer.EmptyBindId, diagnostic.Id);
        Assert.StartsWith("Affix.Bind", diagnostic.GetMessage());
    }

    [Fact]
    public void A_Class_Inheriting_A_Disabled_Empty_Default_Is_Still_An_Error()
    {
        var diagnostics = Analyze("""
            public abstract class Enchant : Talent
            {
            #pragma warning disable SIMFELL001
                public override void Bind(Hero hero) { }
            #pragma warning restore SIMFELL001
            }
            public class Stag : Enchant { }
            """);
        Assert.Equal(EmptyBindAnalyzer.InheritedEmptyBindId, Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void A_Bind_With_A_Statement_Is_No_Error()
    {
        Assert.Empty(Analyze("""
            public class Loud : Talent { public override void Bind(Hero hero) { hero.Level++; } }
            public class Short : Talent { public override void Bind(Hero hero) => hero.Level = 2; }
            """));
    }

    [Fact]
    public void An_Abstract_Bind_And_A_Non_Virtual_Bind_Are_No_Error()
    {
        Assert.Empty(Analyze("""
            public abstract class Stone : Talent { }
            public class Gem { public void Bind(Hero hero) { } }
            """));
    }

    [Fact]
    public void A_Disabled_Empty_Bind_Is_No_Error()
    {
        Assert.Empty(Analyze("""
            public class Quiet : Talent
            {
            #pragma warning disable SIMFELL001
                public override void Bind(Hero hero) { }
            #pragma warning restore SIMFELL001
            }
            """));
    }

    private static ImmutableArray<Diagnostic> Analyze(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create("Content",
            [CSharpSyntaxTree.ParseText(Hooks), CSharpSyntaxTree.ParseText(source)],
            references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        return compilation.WithAnalyzers([new EmptyBindAnalyzer()]).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
    }
}
