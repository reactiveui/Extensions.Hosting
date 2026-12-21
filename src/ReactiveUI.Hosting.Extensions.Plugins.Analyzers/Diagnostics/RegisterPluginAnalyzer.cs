// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics;

/// <summary>Reports classes marked with <c>[RegisterPlugin]</c> that the plug-in source generator cannot create.</summary>
/// <remarks>The rules are the generator's own, from the <see cref="PluginTypeRules"/> both compile, so every class reported here
/// is one the generator leaves out of the assembly's provider.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RegisterPluginAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The message text for each <see cref="PluginTypeViolation"/>, indexed by its value.</summary>
    private static readonly string[] ViolationReasons =
    [
        string.Empty,
        "is abstract or static",
        "is generic or nested in a generic type",
        "does not implement IPlugin",
        "is private, protected or file-local, or is nested in such a type",
        "has no public or internal parameterless constructor",
        "has a PluginOrder value that is not an int or an enum value that fits in an int",
    ];

    /// <summary>Gets the diagnostics this analyzer reports.</summary>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.UncreatablePluginRule];

    /// <summary>Registers the marked-class analysis for compilations that reference a plug-in package.</summary>
    /// <param name="context">The analysis context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public override void Initialize(AnalysisContext context)
    {
        ArgumentExceptionHelper.ThrowIfNull(context);

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static startContext =>
        {
            var libraries = ReferencedPluginLibraries.Resolve(startContext.Compilation);
            if (libraries.Count == 0)
            {
                return;
            }

            startContext.RegisterSymbolAction(new MarkedPluginCheck(libraries).AnalyzeType, SymbolKind.NamedType);
        });
    }

    /// <summary>Gets the message text for a broken rule.</summary>
    /// <param name="violation">The rule the class breaks.</param>
    /// <returns>The text that completes "`Name` ...".</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string GetReason(PluginTypeViolation violation) => ViolationReasons[(int)violation];

    /// <summary>Checks each type marked with a plug-in package's <c>[RegisterPlugin]</c> against the generator's rules.</summary>
    /// <param name="Libraries">The plug-in packages the compilation references.</param>
    private sealed record MarkedPluginCheck(List<PluginLibrarySymbols> Libraries)
    {
        /// <summary>Reports a marked type the generator cannot create.</summary>
        /// <param name="context">The symbol analysis context.</param>
        internal void AnalyzeType(SymbolAnalysisContext context)
        {
            var type = (INamedTypeSymbol)context.Symbol;
            foreach (var library in Libraries)
            {
                if (!PluginScanRules.HasAttribute(type, library.RegisterPluginAttribute))
                {
                    continue;
                }

                var violation = PluginTypeRules.Validate(type, library, out _);
                if (violation == PluginTypeViolation.None)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.UncreatablePluginRule, type.Locations[0], type.Name, GetReason(violation)));
            }
        }
    }
}
