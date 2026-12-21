// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias analyzers;

using UnregisteredPluginAnalyzer = analyzers::ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics.UnregisteredPluginAnalyzer;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for RXHP002, which reports public plug-ins that scanning stops finding once an assembly marks others.</summary>
public class UnregisteredPluginAnalyzerTests
{
    /// <summary>The diagnostic id under test.</summary>
    private const string RuleId = "RXHP002";

    /// <summary>Unmarked plug-in classes of the core package: one scanning finds, and several it never would.</summary>
    private const string UnmarkedCorePlugins =
        """
        namespace Sample
        {
            using Microsoft.Extensions.DependencyInjection;
            using ReactiveUI.Hosting.Extensions.Plugins;

            public sealed class ScannedPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            public static class Outer { public sealed class NestedScannedPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } } }
            internal sealed class InternalPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            internal static class InternalOuter { public sealed class HiddenNestedPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } } }
            public abstract class AbstractPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            public sealed class GenericPlugin<T> : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            public struct StructPlugin : IPlugin { public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { } }
            public static class StaticHelper { }
            public sealed class NotAPlugin { }
        }
        """;

    /// <summary>A marked plug-in of the core package.</summary>
    private const string MarkedCorePlugin =
        """
        namespace Sample
        {
            [ReactiveUI.Hosting.Extensions.Plugins.RegisterPlugin]
            public sealed class MarkedPlugin : ReactiveUI.Hosting.Extensions.Plugins.IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, Microsoft.Extensions.DependencyInjection.IServiceCollection serviceCollection) { }
            }
        }
        """;

    /// <summary>Verifies that once an assembly marks a plug-in, only its public, scannable unmarked plug-ins are reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_AssemblyMarksPlugins_ReportsScannableUnmarkedPlugins()
    {
        var compilation = TestCompilation.Create(UnmarkedCorePlugins + MarkedCorePlugin, TestCompilation.CoreReferences);

        var messages = await AnalyzerRun.GetMessagesAsync(compilation, new UnregisteredPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEquivalentTo(
            [
                "`NestedScannedPlugin` is not marked with [RegisterPlugin], but this assembly marks other plug-ins, so plug-in scanning will not find it",
                "`ScannedPlugin` is not marked with [RegisterPlugin], but this assembly marks other plug-ins, so plug-in scanning will not find it",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that an assembly that marks no plug-ins is scanned as before, so nothing is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_AssemblyMarksNoPlugins_ReportsNothing()
    {
        var messages = await AnalyzerRun.GetMessagesAsync(TestCompilation.Create(UnmarkedCorePlugins, TestCompilation.CoreReferences), new UnregisteredPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEmpty();
    }

    /// <summary>Verifies that each package is judged on its own: marking a reactive shim plug-in does not affect core plug-ins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_OtherPackageMarksPlugins_ReportsOnlyThatPackage()
    {
        const string reactiveSource =
            """
            namespace Sample
            {
                [ReactiveUI.Hosting.Extensions.Reactive.Plugins.RegisterPlugin]
                public sealed class MarkedReactivePlugin : ReactiveUI.Hosting.Extensions.Reactive.Plugins.IPlugin
                {
                    public void ConfigureHost(object hostBuilderContext, Microsoft.Extensions.DependencyInjection.IServiceCollection serviceCollection) { }
                }

                public sealed class UnmarkedReactivePlugin : ReactiveUI.Hosting.Extensions.Reactive.Plugins.IPlugin
                {
                    public void ConfigureHost(object hostBuilderContext, Microsoft.Extensions.DependencyInjection.IServiceCollection serviceCollection) { }
                }
            }
            """;
        var compilation = TestCompilation.Create(UnmarkedCorePlugins + reactiveSource, TestCompilation.BothReferences);

        var messages = await AnalyzerRun.GetMessagesAsync(compilation, new UnregisteredPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEquivalentTo(
            ["`UnmarkedReactivePlugin` is not marked with [RegisterPlugin], but this assembly marks other plug-ins, so plug-in scanning will not find it"]);
    }

    /// <summary>Verifies that a project without a plug-in package is not analyzed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_NoPluginPackage_ReportsNothing()
    {
        var messages = await AnalyzerRun.GetMessagesAsync(TestCompilation.Create("public sealed class Plain { }", TestCompilation.FrameworkReferences), new UnregisteredPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEmpty();
    }

    /// <summary>Verifies that the analyzer describes RXHP002 as a compilation-end warning and rejects a null context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnregisteredPluginAnalyzer_Descriptor_IsRxhp002AndInitializeGuardsContext()
    {
        var analyzer = new UnregisteredPluginAnalyzer();
        var descriptor = analyzer.SupportedDiagnostics.Single();

        await Assert.That(descriptor.Id).IsEqualTo(RuleId);
        await Assert.That(descriptor.DefaultSeverity).IsEqualTo(DiagnosticSeverity.Warning);
        await Assert.That(descriptor.CustomTags).Contains(WellKnownDiagnosticTags.CompilationEnd);
        await Assert.That(() => analyzer.Initialize(null!)).Throws<ArgumentNullException>();
    }
}
