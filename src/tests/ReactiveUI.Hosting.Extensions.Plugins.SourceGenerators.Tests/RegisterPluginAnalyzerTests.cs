// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias analyzers;

using RegisterPluginAnalyzer = analyzers::ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics.RegisterPluginAnalyzer;
using Violation = analyzers::ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers.PluginTypeViolation;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Tests for RXHP001, which reports marked classes generated code cannot create.</summary>
public class RegisterPluginAnalyzerTests
{
    /// <summary>The diagnostic id under test.</summary>
    private const string RuleId = "RXHP001";

    /// <summary>Gets the names of every class the generator skips.</summary>
    /// <returns>The class names.</returns>
    public static IEnumerable<string> UncreatableCases()
    {
        foreach (var plugin in UncreatablePluginSources.Cases)
        {
            yield return plugin.Name;
        }
    }

    /// <summary>Verifies that each class the generator skips gets RXHP001 naming it and the reason, for either package.</summary>
    /// <param name="name">The class name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(UncreatableCases))]
    public async Task Analyze_UncreatableMarkedClass_ReportsReason(string name)
    {
        var plugin = UncreatablePluginSources.Find(name);
        foreach (var (packageNamespace, references) in new[]
                 {
                     ("ReactiveUI.Hosting.Extensions.Plugins", TestCompilation.CoreReferences),
                     ("ReactiveUI.Hosting.Extensions.Reactive.Plugins", TestCompilation.ReactiveReferences),
                 })
        {
            var compilation = TestCompilation.Create(UncreatablePluginSources.Wrap(plugin.Declarations, packageNamespace), references, parseOptions: TestCompilation.LatestParseOptions);

            var messages = await AnalyzerRun.GetMessagesAsync(compilation, new RegisterPluginAnalyzer(), RuleId);

            await Assert.That(messages).IsEquivalentTo([$"`{plugin.Name}` {plugin.Reason}, so the plug-in source generator cannot create it"]);
        }
    }

    /// <summary>Verifies that marked classes generated code can create, and unmarked classes, are not reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_CreatableOrUnmarkedClasses_ReportsNothing()
    {
        const string declarations =
            $$"""
            public enum Stage { Late = 4 }
            [RegisterPlugin] [PluginOrder] public sealed class EmptyOrderPlugin : IPlugin { {{UncreatablePluginSources.ConfigureHost}} }
            [RegisterPlugin] [PluginOrder(Stage.Late)] internal sealed class EnumOrderPlugin : IPlugin { {{UncreatablePluginSources.ConfigureHost}} }
            [RegisterPlugin] [PluginOrder(-3L)] public sealed class LongOrderPlugin : IPlugin { internal LongOrderPlugin() { } {{UncreatablePluginSources.ConfigureHost}} }
            public class Holder { [RegisterPlugin] protected internal sealed class ProtectedInternalPlugin : IPlugin { {{UncreatablePluginSources.ConfigureHost}} } }
            public abstract class UnmarkedAbstract : IPlugin { {{UncreatablePluginSources.ConfigureHost}} }
            """;
        var compilation = TestCompilation.Create(UncreatablePluginSources.Wrap(declarations), TestCompilation.CoreReferences, parseOptions: TestCompilation.LatestParseOptions);

        var messages = await AnalyzerRun.GetMessagesAsync(compilation, new RegisterPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEmpty();
    }

    /// <summary>Verifies that a project without a plug-in package is not analyzed, even with a marker of the same name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Analyze_NoPluginPackage_ReportsNothing()
    {
        const string source =
            """
            namespace ReactiveUI.Hosting.Extensions.Plugins
            {
                public sealed class RegisterPluginAttribute : System.Attribute { }

                [RegisterPlugin] public abstract class LookAlike { }
            }
            """;

        var messages = await AnalyzerRun.GetMessagesAsync(TestCompilation.Create(source, TestCompilation.FrameworkReferences), new RegisterPluginAnalyzer(), RuleId);

        await Assert.That(messages).IsEmpty();
    }

    /// <summary>Verifies that the analyzer describes RXHP001 and rejects a null context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegisterPluginAnalyzer_Descriptor_IsRxhp001AndInitializeGuardsContext()
    {
        var analyzer = new RegisterPluginAnalyzer();

        await Assert.That(analyzer.SupportedDiagnostics.Single().Id).IsEqualTo(RuleId);
        await Assert.That(analyzer.SupportedDiagnostics.Single().DefaultSeverity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(() => analyzer.Initialize(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that every violation the rules can return has a reason RXHP001 can give.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetReason_EveryViolation_HasText()
    {
        var missing = new List<Violation>();
        foreach (var violation in Enum.GetValues<Violation>())
        {
            if (violation != Violation.None && string.IsNullOrEmpty(RegisterPluginAnalyzer.GetReason(violation)))
            {
                missing.Add(violation);
            }
        }

        await Assert.That(missing).IsEmpty();
    }
}
