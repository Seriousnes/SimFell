using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace FellowshipSim.Core.Generators;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TunedReadAnalyzer : DiagnosticAnalyzer
{
    public const string UntunedReadId = "SIMFELL003";

    private const string AuraDefType = "FellowshipSim.Core.Domain.AuraDef";

    private const string CopyMethodStart = "With";

    public static readonly DiagnosticDescriptor UntunedRead = new(
        UntunedReadId, "A read of a tuned value does not go through the hero's tunings",
        "{0} {1}, so an override does not change it; read it through {2}", "Content", DiagnosticSeverity.Error, false);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(UntunedRead);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeField, OperationKind.FieldReference);
        context.RegisterOperationAction(AnalyzeWith, OperationKind.With);
        context.RegisterOperationAction(AnalyzeCall, OperationKind.Invocation);
    }

    private static void AnalyzeField(OperationAnalysisContext context)
    {
        var field = ((IFieldReferenceOperation)context.Operation).Field;
        if (!field.IsStatic || !IsInScope(context.ContainingSymbol)) return;
        var record = TuningNames.RecordOf(field);
        var tuning = record.GetTypeMembers(TuningNames.Tuning).FirstOrDefault(TuningNames.IsTuning);
        if (tuning == null || tuning.GetMembers(field.Name).IsEmpty) return;
        if (TunedKind.Of(record) is { } kind && TuningNames.IsAbilityFieldConstant(kind, field.Name)) return;
        if (NeedsConstant(context.Operation)) return;
        context.ReportDiagnostic(Diagnostic.Create(UntunedRead, context.Operation.Syntax.GetLocation(),
            context.Operation.Syntax, "is the compiled value of " + record.Name, TuningNames.Tuned));
    }

    private static void AnalyzeWith(OperationAnalysisContext context) => AnalyzeCopy(context, ((IWithOperation)context.Operation).Operand);

    private static void AnalyzeCall(OperationAnalysisContext context)
    {
        var call = (IInvocationOperation)context.Operation;
        if (call.TargetMethod.Name.StartsWith(CopyMethodStart, StringComparison.Ordinal)) AnalyzeCopy(context, call.Instance);
    }

    private static void AnalyzeCopy(OperationAnalysisContext context, IOperation? copied)
    {
        ISymbol? aura = copied switch
        {
            IFieldReferenceOperation { Field: { IsStatic: true } field } => field,
            IPropertyReferenceOperation { Property: { IsStatic: true } property } => property,
            _ => null,
        };
        if (aura == null || copied!.Type?.ToDisplayString() != AuraDefType || !IsInScope(context.ContainingSymbol)) return;
        if (!aura.DeclaringSyntaxReferences.Any(reference => IsTunedAura(reference.GetSyntax(context.CancellationToken)))) return;
        context.ReportDiagnostic(Diagnostic.Create(UntunedRead, context.Operation.Syntax.GetLocation(),
            aura.Name, "is copied with its compiled values", "Tunings.Aura"));
    }

    private static bool IsTunedAura(SyntaxNode declaration)
    {
        var made = declaration switch
        {
            VariableDeclaratorSyntax variable => variable.Initializer?.Value,
            PropertyDeclarationSyntax property => property.Initializer?.Value,
            _ => null,
        };
        return made is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: TuningNames.Tuned } };
    }

    private static bool IsInScope(ISymbol symbol)
    {
        for (var type = symbol as INamedTypeSymbol ?? symbol.ContainingType; type != null; type = type.ContainingType)
        {
            if (TuningNames.IsTuning(type)) return false;
        }
        var space = symbol.ContainingNamespace.ToDisplayString();
        return TuningNames.IsIn(space, TuningNames.HeroesNamespace) || TuningNames.IsIn(space, TuningNames.CustomizationNamespace);
    }

    private static bool NeedsConstant(IOperation operation)
    {
        if (operation.Parent is INameOfOperation or IConstantPatternOperation) return true;
        foreach (var node in operation.Syntax.Ancestors())
        {
            if (node is AttributeSyntax or ParameterSyntax or PatternSyntax or SwitchLabelSyntax) return true;
            if (node is StatementSyntax or MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax) return false;
        }
        return false;
    }
}
