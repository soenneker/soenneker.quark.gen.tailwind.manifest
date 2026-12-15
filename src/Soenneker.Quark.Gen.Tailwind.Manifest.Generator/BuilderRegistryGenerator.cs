using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Text;

namespace Soenneker.Quark.Gen.Tailwind.Manifest.Generator;

[Generator]
public sealed class BuilderRegistryGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterSourceOutput(context.CompilationProvider, static (output, compilation) =>
        {
            var types = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                if (assembly.Name.StartsWith("Soenneker.Quark.", StringComparison.Ordinal))
                    Collect(assembly.GlobalNamespace, types);
            }

            var source = new StringBuilder("""
                namespace Soenneker.Quark.Gen.Tailwind.Manifest.BuildTasks;

                internal static partial class BuilderRegistry
                {
                    private static partial void RegisterTypes()
                    {

                """);
            foreach (INamedTypeSymbol type in types)
            {
                output.CancellationToken.ThrowIfCancellationRequested();
                source.Append("        Register(typeof(").Append(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).AppendLine("));");
            }

            output.AddSource("BuilderRegistry.g.cs", source.AppendLine("    }").AppendLine("}").ToString());
        });
    }

    private static void Collect(INamespaceSymbol scope, HashSet<INamedTypeSymbol> types)
    {
        foreach (INamespaceSymbol child in scope.GetNamespaceMembers())
            Collect(child, types);

        foreach (INamedTypeSymbol type in scope.GetTypeMembers())
        {
            if (!type.IsGenericType)
                Collect(type, types);
        }
    }

    private static void Collect(INamedTypeSymbol type, HashSet<INamedTypeSymbol> types)
    {
        if (type.DeclaredAccessibility != Accessibility.Public || !type.CanBeReferencedByName ||
            !type.ContainingAssembly.Name.StartsWith("Soenneker.Quark.", StringComparison.Ordinal) || !types.Add(type))
            return;

        // Inherited properties can return closed types such as ColorPaletteBuilder<TextColorBuilder>.
        for (INamedTypeSymbol? current = type; current != null; current = current.BaseType)
        {
            foreach (ISymbol member in current.GetMembers())
            {
                if (member.DeclaredAccessibility != Accessibility.Public)
                    continue;

                switch (member)
                {
                    case INamedTypeSymbol { Arity: 0 } nested:
                        Collect(nested, types);
                        break;
                    case IPropertySymbol { Type: INamedTypeSymbol propertyType }:
                        Collect(propertyType, types);
                        break;
                    case IMethodSymbol { IsGenericMethod: false, ReturnType: INamedTypeSymbol returnType }:
                        Collect(returnType, types);
                        break;
                }
            }
        }
    }
}
