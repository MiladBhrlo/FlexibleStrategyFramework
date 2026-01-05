using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace FlexibleStrategyFramework.SourceGenerators;

[Generator]
public class IncrementalStrategyStepGenerator : IIncrementalGenerator
{
    private const string StrategyStepAttributeName = "StrategyStepAttribute";
    private const string StrategyStepAttributeFullName = "FlexibleStrategyFramework.SourceGenerators.StrategyStepAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Step 1: Filter classes with [StrategyStep] attribute
        var classDeclarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, cancellationToken) =>
                    IsClassWithAttributes(syntaxNode, cancellationToken),
                transform: static (generatorSyntaxContext, cancellationToken) =>
                    GetClassForSourceGeneration(generatorSyntaxContext, cancellationToken))
            .Where(static classDecl => classDecl is not null)
            .Collect();

        // Step 2: Combine with compilation
        var compilationAndClasses = context.CompilationProvider.Combine(classDeclarations);

        // Step 3: Generate source code
        context.RegisterSourceOutput(compilationAndClasses,
            static (sourceProductionContext, sourceContext) =>
                Execute(sourceContext.Left, sourceContext.Right, sourceProductionContext));
    }

    private static bool IsClassWithAttributes(SyntaxNode syntaxNode, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // We're looking for class declarations with attributes
        return syntaxNode is ClassDeclarationSyntax classDeclaration &&
               classDeclaration.AttributeLists.Count > 0;
    }

    private static ClassDeclarationSyntax GetClassForSourceGeneration(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        // Get the class symbol
        var classSymbol = semanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken);
        if (classSymbol == null)
            return null;

        // Check if the class has [StrategyStep] attribute
        var hasStrategyStepAttribute = classSymbol.GetAttributes()
            .Any(attr => attr.AttributeClass?.Name == StrategyStepAttributeName ||
                        attr.AttributeClass?.Name == "StrategyStep");

        return hasStrategyStepAttribute ? classDeclaration : null;
    }

    private static void Execute(
        Compilation compilation,
        ImmutableArray<ClassDeclarationSyntax> classDeclarations,
        SourceProductionContext context)
    {
        if (classDeclarations.IsDefaultOrEmpty)
            return;

        try
        {
            // Get the StrategyStepAttribute symbol
            var attributeSymbol = compilation.GetTypeByMetadataName(StrategyStepAttributeFullName);
            if (attributeSymbol == null)
                return;

            foreach (var classDeclaration in classDeclarations)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                var semanticModel = compilation.GetSemanticModel(classDeclaration.SyntaxTree);
                var classSymbol = semanticModel.GetDeclaredSymbol(classDeclaration) as INamedTypeSymbol;

                if (classSymbol == null)
                    continue;

                // Get the [StrategyStep] attribute
                var attributeData = classSymbol.GetAttributes()
                    .FirstOrDefault(a => a.AttributeClass?.Equals(attributeSymbol, SymbolEqualityComparer.Default) == true ||
                                        a.AttributeClass?.Name == StrategyStepAttributeName);

                if (attributeData == null)
                    continue;

                // Generate source code
                var source = GenerateStrategyRegistration(classSymbol, attributeData);
                var fileName = $"{classSymbol.Name}_Registration.g.cs";

                context.AddSource(fileName, SourceText.From(source, Encoding.UTF8));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    new DiagnosticDescriptor(
                        id: "FSF001",
                        title: "Source Generation Error",
                        messageFormat: "Error generating strategy registration: {0}",
                        category: "FlexibleStrategyFramework",
                        DiagnosticSeverity.Error,
                        isEnabledByDefault: true),
                    Location.None,
                    ex.Message));
        }
    }

    private static string GenerateStrategyRegistration(INamedTypeSymbol classSymbol, AttributeData attributeData)
    {
        var namespaceName = classSymbol.ContainingNamespace.ToDisplayString();
        var className = classSymbol.Name;

        // Get attribute properties
        var contextType = GetContextType(attributeData);
        var stepName = GetNamedArgumentValue(attributeData, "StepName") as string ?? className;
        var priority = GetNamedArgumentValue(attributeData, "Priority") as int? ?? 100;

        return $$"""
                // <auto-generated/>
                #nullable enable
                
                using Microsoft.Extensions.DependencyInjection;
                using FlexibleStrategyFramework.Abstractions;
                using {{namespaceName}};
                
                namespace {{namespaceName}}
                {
                    /// <summary>
                    /// Auto-generated extension methods for {{className}}
                    /// </summary>
                    [System.CodeDom.Compiler.GeneratedCode("FlexibleStrategyFramework.SourceGenerators", "1.0.0")]
                    public static partial class {{className}}Extensions
                    {
                        /// <summary>
                        /// Registers {{className}} as a strategy step
                        /// </summary>
                        public static IServiceCollection Add{{className}}(this IServiceCollection services)
                        {
                            services.AddTransient<IStrategyStep<{{contextType}}>, {{className}}>();
                            return services;
                        }
                        
                        /// <summary>
                        /// Creates a pre-configured instance of {{className}}
                        /// </summary>
                        public static {{className}} Create{{className}}()
                        {
                            return new {{className}}();
                        }
                    }
                }
                
                // Auto-generated metadata for {{className}}
                [System.Runtime.CompilerServices.CompilerGenerated]
                [System.CodeDom.Compiler.GeneratedCode("FlexibleStrategyFramework.SourceGenerators", "1.0.0")]
                internal static class {{className}}Metadata
                {
                    public const string StepName = "{{stepName}}";
                    public const int Priority = {{priority}};
                    public const string ContextType = "{{contextType}}";
                }
                """;
    }

    private static string GetContextType(AttributeData attributeData)
    {
        // Get context type from constructor argument
        if (attributeData.ConstructorArguments.Length > 0)
        {
            var contextType = attributeData.ConstructorArguments[0].Value as INamedTypeSymbol;
            return contextType?.ToDisplayString() ?? "FlexibleStrategyFramework.Abstractions.IContext";
        }

        return "FlexibleStrategyFramework.Abstractions.IContext";
    }

    private static object? GetNamedArgumentValue(AttributeData attributeData, string argumentName)
    {
        foreach (var namedArgument in attributeData.NamedArguments)
        {
            if (namedArgument.Key == argumentName)
                return namedArgument.Value.Value;
        }

        return null;
    }
}