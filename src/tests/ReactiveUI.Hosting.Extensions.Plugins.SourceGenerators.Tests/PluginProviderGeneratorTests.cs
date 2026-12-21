// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Snapshot tests of the sources <see cref="PluginProviderGenerator"/> writes.</summary>
public class PluginProviderGeneratorTests
{
    /// <summary>The hint name of the core package's host extensions.</summary>
    private const string CoreHostExtensionsHint = "ReactiveUI.Hosting.Extensions.Plugins.GeneratedPluginHostExtensions.g.cs";

    /// <summary>Plug-ins of the core package, with enum, int, default and tied orders, an internal class and a nested class.</summary>
    private const string CorePluginsSource =
        """
        using Microsoft.Extensions.DependencyInjection;
        using ReactiveUI.Hosting.Extensions.Plugins;

        namespace Sample
        {
            public enum Stage
            {
                First = -1,
                Last = 9,
            }

            [RegisterPlugin]
            [PluginOrder(Stage.Last)]
            public sealed class LastPlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }

            [RegisterPlugin]
            internal sealed class DefaultOrderPlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }

            [RegisterPlugin]
            [PluginOrder(Stage.First)]
            public class FirstPlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }

            [RegisterPlugin]
            [PluginOrder(5)]
            public sealed class TiedPlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }

            public static class Container
            {
                [RegisterPlugin]
                [PluginOrder(order: 5)]
                internal sealed class NestedPlugin : IPlugin
                {
                    internal NestedPlugin()
                    {
                    }

                    public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                    {
                    }
                }
            }

            [RegisterPlugin]
            [PluginOrder]
            public sealed class EmptyOrderPlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }
        }
        """;

    /// <summary>One plug-in of each package.</summary>
    private const string BothPackagesSource =
        """
        using Microsoft.Extensions.DependencyInjection;

        namespace Sample
        {
            [ReactiveUI.Hosting.Extensions.Plugins.RegisterPlugin]
            public sealed class CorePlugin : ReactiveUI.Hosting.Extensions.Plugins.IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }

            [ReactiveUI.Hosting.Extensions.Reactive.Plugins.RegisterPlugin]
            [ReactiveUI.Hosting.Extensions.Reactive.Plugins.PluginOrder(3)]
            public sealed class ReactivePlugin : ReactiveUI.Hosting.Extensions.Reactive.Plugins.IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }
        }
        """;

    /// <summary>A plug-in of the reactive shim package.</summary>
    private const string ReactivePluginSource =
        """
        using Microsoft.Extensions.DependencyInjection;
        using ReactiveUI.Hosting.Extensions.Reactive.Plugins;

        namespace Sample
        {
            [RegisterPlugin]
            public sealed class ReactivePlugin : IPlugin
            {
                public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
                {
                }
            }
        }
        """;

    /// <summary>An application with no plug-ins of its own.</summary>
    private const string ApplicationSource =
        """
        namespace Sample.App
        {
            public static class Program
            {
            }
        }
        """;

    /// <summary>A library whose type with the generated provider's name and namespace is internal, so other assemblies cannot create it.</summary>
    private const string NotProvidersSource =
        """
        using ReactiveUI.Hosting.Extensions.Plugins;

        namespace ReactiveUI.Hosting.Extensions.Plugins.Generated.Sample.Other
        {
            internal sealed class GeneratedPluginProvider : IPluginProvider
            {
                public int Count => 0;

                public IPlugin CreatePlugin(int index) => throw new System.ArgumentOutOfRangeException(nameof(index));

                public int GetOrder(int index) => throw new System.ArgumentOutOfRangeException(nameof(index));
            }
        }
        """;

    /// <summary>Verifies the provider and host extensions generated for core plug-ins, sorted by order then name, compile at C# 7.3.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_CorePlugins_WritesSortedProviderAndHostExtensions()
    {
        var run = TestCompilation.Run(TestCompilation.Create(CorePluginsSource, TestCompilation.CoreReferences));

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(await GeneratorSnapshot.CompareAsync(run.Driver, nameof(Generate_CorePlugins_WritesSortedProviderAndHostExtensions))).IsEmpty();
    }

    /// <summary>Verifies that a reactive shim plug-in gets a provider in the shim's namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_ReactivePlugin_WritesProviderInReactiveNamespace()
    {
        var run = TestCompilation.Run(TestCompilation.Create(ReactivePluginSource, TestCompilation.ReactiveReferences));

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(await GeneratorSnapshot.CompareAsync(run.Driver, nameof(Generate_ReactivePlugin_WritesProviderInReactiveNamespace))).IsEmpty();
    }

    /// <summary>Verifies that a project referencing both packages gets a provider and host extensions for each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_BothPackages_WritesSourcesForEach()
    {
        var run = TestCompilation.Run(TestCompilation.Create(BothPackagesSource, TestCompilation.BothReferences));

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(await GeneratorSnapshot.CompareAsync(run.Driver, nameof(Generate_BothPackages_WritesSourcesForEach))).IsEmpty();
    }

    /// <summary>Verifies that an application with no plug-ins of its own configures the public providers of the libraries it references, and nothing else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_ApplicationReferencingPluginLibraries_ConfiguresTheirProviders()
    {
        var library = TestCompilation.Run(TestCompilation.Create(CorePluginsSource, TestCompilation.CoreReferences)).Output;
        var other = TestCompilation.Create(NotProvidersSource, TestCompilation.CoreReferences, "Sample.Other");
        var application = TestCompilation.Create(
            ApplicationSource,
            [.. TestCompilation.CoreReferences, library.ToMetadataReference(), other.ToMetadataReference()],
            "Sample.App");

        var run = TestCompilation.Run(application);

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(TestCompilation.GetHintNames(run)).IsEquivalentTo([CoreHostExtensionsHint]);
        await Assert.That(await GeneratorSnapshot.CompareAsync(run.Driver, nameof(Generate_ApplicationReferencingPluginLibraries_ConfiguresTheirProviders))).IsEmpty();
    }

    /// <summary>Verifies that an application granted <c>InternalsVisibleTo</c> by a plug-in library sees no second copy of its generated types, so both compile cleanly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_LibraryGrantingInternalsVisibleTo_GeneratedTypesDoNotClash()
    {
        const string friendSource =
            """
            [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Sample.App")]

            namespace Sample
            """;
        const string callerSource =
            """
            using Microsoft.Extensions.Hosting;
            using ReactiveUI.Hosting.Extensions.Plugins.Generated.Sample.App;

            namespace Sample.App
            {
                public static class Startup
                {
                    public static IHostBuilder Configure(IHostBuilder builder) => builder.ConfigureGeneratedPlugins();
                }
            }
            """;
        var library = TestCompilation.Run(TestCompilation.Create(CorePluginsSource.Replace("namespace Sample", friendSource, StringComparison.Ordinal), TestCompilation.CoreReferences)).Output;
        var application = TestCompilation.Create(callerSource, [.. TestCompilation.CoreReferences, library.ToMetadataReference()], "Sample.App");

        var run = TestCompilation.Run(application);

        await Assert.That(TestCompilation.GetProblems(library)).IsEmpty();
        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(TestCompilation.GetSource(run, CoreHostExtensionsHint)).Contains("Generated.Sample.Plugins.GeneratedPluginProvider()");
    }

    /// <summary>Verifies that a project without a plug-in package gets no source, even when it declares a marker of the same name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_NoPluginPackage_WritesNothing()
    {
        const string ownMarkerSource =
            """
            namespace ReactiveUI.Hosting.Extensions.Plugins
            {
                public sealed class RegisterPluginAttribute : System.Attribute
                {
                }
            }

            namespace Sample
            {
                [ReactiveUI.Hosting.Extensions.Plugins.RegisterPlugin]
                public sealed class LookAlike
                {
                }
            }
            """;

        var run = TestCompilation.Run(TestCompilation.Create(ownMarkerSource, TestCompilation.FrameworkReferences));

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(TestCompilation.GetHintNames(run)).IsEmpty();
    }

    /// <summary>Verifies that marked classes generated code cannot create are left out, so no provider is written for them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Generate_OnlyUncreatablePlugins_WritesNoProvider()
    {
        var compilation = TestCompilation.Create(UncreatablePluginSources.All, TestCompilation.CoreReferences, parseOptions: TestCompilation.LatestParseOptions);

        var run = TestCompilation.Run(compilation);

        await Assert.That(TestCompilation.GetHintNames(run)).IsEquivalentTo([CoreHostExtensionsHint]);
        await Assert.That(TestCompilation.GetSource(run, CoreHostExtensionsHint)).Contains("ConfigurePluginProviders(hostBuilder);");
    }

    /// <summary>Verifies that an unnamed compilation and an assembly name that is not a valid namespace still get a provider that compiles.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <param name="expectedNamespace">The provider namespace the name maps to.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null, "ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated.Anonymous")]
    [Arguments("class.1st-app..Plug ins", "ReactiveUI.Hosting.Extensions.Reactive.Plugins.Generated._class._1st_app._.Plug_ins")]
    public async Task Generate_UnusualAssemblyName_WritesProviderInValidNamespace(string? assemblyName, string expectedNamespace)
    {
        var run = TestCompilation.Run(TestCompilation.Create(ReactivePluginSource, TestCompilation.ReactiveReferences, assemblyName));

        await Assert.That(TestCompilation.GetProblems(run.Output)).IsEmpty();
        await Assert.That(TestCompilation.GetSource(run, "ReactiveUI.Hosting.Extensions.Reactive.Plugins.GeneratedPluginProvider.g.cs")).Contains($"namespace {expectedNamespace}\n");
    }
}
