// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics;

/// <summary>Reports public plug-in classes left unmarked in an assembly that marks other plug-ins with <c>[RegisterPlugin]</c>.</summary>
/// <remarks>Once an assembly has a generated provider, plug-in scanning creates only the provider's plug-ins, so an unmarked class
/// that reflection scanning used to find would be silently dropped. Whether the assembly marks any class is only known once
/// every type has been seen, so the report is made when the compilation ends.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnregisteredPluginAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostics this analyzer reports.</summary>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.UnregisteredPluginRule];

    /// <summary>Registers the plug-in collection for compilations that reference a plug-in package.</summary>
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

            var collector = new PluginCollector(libraries);
            startContext.RegisterSymbolAction(collector.AnalyzeType, SymbolKind.NamedType);
            startContext.RegisterCompilationEndAction(collector.ReportUnregistered);
        });
    }

    /// <summary>Collects, per plug-in package, whether the compilation marks a plug-in and which scannable plug-ins it leaves unmarked.</summary>
    private sealed class PluginCollector
    {
        /// <summary>Guards the collected state, which symbol actions update from several threads.</summary>
        private readonly Lock _gate = new();

        /// <summary>The plug-in packages the compilation references.</summary>
        private readonly List<PluginLibrarySymbols> _libraries;

        /// <summary>Whether the compilation marks a plug-in, per package.</summary>
        private readonly bool[] _registersPlugins;

        /// <summary>The scannable plug-in classes left unmarked, per package.</summary>
        private readonly List<INamedTypeSymbol>[] _unregistered;

        /// <summary>Initializes a new instance of the <see cref="PluginCollector"/> class.</summary>
        /// <param name="libraries">The plug-in packages the compilation references.</param>
        internal PluginCollector(List<PluginLibrarySymbols> libraries)
        {
            _libraries = libraries;
            _registersPlugins = new bool[libraries.Count];
            _unregistered = new List<INamedTypeSymbol>[libraries.Count];
            for (var index = 0; index < _unregistered.Length; index++)
            {
                _unregistered[index] = [];
            }
        }

        /// <summary>Records whether a type is a marked plug-in or an unmarked scannable plug-in.</summary>
        /// <param name="context">The symbol analysis context.</param>
        internal void AnalyzeType(SymbolAnalysisContext context)
        {
            var type = (INamedTypeSymbol)context.Symbol;
            for (var index = 0; index < _libraries.Count; index++)
            {
                var library = _libraries[index];
                if (PluginScanRules.HasAttribute(type, library.RegisterPluginAttribute))
                {
                    lock (_gate)
                    {
                        _registersPlugins[index] = true;
                    }
                }
                else if (PluginScanRules.IsScannablePlugin(type, library.PluginInterface))
                {
                    lock (_gate)
                    {
                        _unregistered[index].Add(type);
                    }
                }
            }
        }

        /// <summary>Reports the unmarked plug-ins of every package the compilation marks plug-ins for.</summary>
        /// <param name="context">The compilation analysis context.</param>
        internal void ReportUnregistered(CompilationAnalysisContext context)
        {
            lock (_gate)
            {
                for (var index = 0; index < _libraries.Count; index++)
                {
                    if (!_registersPlugins[index])
                    {
                        continue;
                    }

                    foreach (var type in _unregistered[index])
                    {
                        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.UnregisteredPluginRule, type.Locations[0], type.Name));
                    }
                }
            }
        }
    }
}
