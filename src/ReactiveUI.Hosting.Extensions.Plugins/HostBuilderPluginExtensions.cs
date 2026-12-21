// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.Hosting;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
#else
using ReactiveUI.Hosting.Extensions.Plugins.Internals;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins;
#endif

/// <summary>Provides extension methods for configuring and loading plugins in host builder pipelines.</summary>
/// <remarks>These extension methods enable plugin discovery and configuration for applications using IHostBuilder
/// or IHostApplicationBuilder. They allow developers to register, scan, and load plugins as part of the application's
/// startup process. Use these methods to integrate plugin-based extensibility into your application's hosting
/// lifecycle.</remarks>
public static class HostBuilderPluginExtensions
{
    /// <summary>Stores the plugin builder key value.</summary>
    private const string PluginBuilderKey = nameof(PluginBuilder);

    /// <summary>The number of preceding plugins checked for the same type before the order attribute is read again.</summary>
    private const int SameTypeLookback = 8;

    /// <summary>Attempts to retrieve an existing <see cref="IPluginBuilder"/> instance from the specified properties dictionary, or creates and adds a new instance if one does not exist.</summary>
    /// <param name="properties">The properties dictionary that stores host builder state.</param>
    /// <param name="pluginBuilder">When this method returns, contains the retrieved or newly created <see cref="IPluginBuilder"/> instance.</param>
    /// <returns><see langword="true"/> if an existing <see cref="IPluginBuilder"/> was found in the dictionary; otherwise, <see
    /// langword="false"/> and a new instance is created and added.</returns>
    /// <remarks>This method ensures that the properties dictionary always contains a valid <see
    /// cref="IPluginBuilder"/> instance after the call. If no instance was present, a new one is created and stored for
    /// future retrieval.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryRetrievePluginBuilder(IDictionary<object, object> properties, out IPluginBuilder pluginBuilder) =>
        HostPropertyStore.TryGetOrAdd(properties, PluginBuilderKey, static () => new PluginBuilder(), out pluginBuilder);

    /// <summary>Hands the host's plugin builder to the caller's configuration action.</summary>
    /// <param name="properties">The properties dictionary that stores host builder state.</param>
    /// <param name="configurePlugin">Configures the plugin builder, or <see langword="null"/> to skip configuration.</param>
    /// <returns><see langword="true"/> on the first call for this host, when plugin scanning still has to be registered.</returns>
    private static bool ConfigurePluginBuilder(IDictionary<object, object> properties, Action<IPluginBuilder?>? configurePlugin)
    {
        var alreadyConfigured = TryRetrievePluginBuilder(properties, out var pluginBuilder);
        configurePlugin?.Invoke(pluginBuilder);
        return !alreadyConfigured;
    }

    /// <summary>Retrieves the order value specified by the <see cref="PluginOrderAttribute"/> applied to the plugin type.</summary>
    /// <param name="pluginType">The plugin type whose order should be retrieved.</param>
    /// <returns>The order value defined by the <see cref="PluginOrderAttribute"/> on the plugin type; returns 0 if the attribute
    /// is not present.</returns>
    private static int GetOrder(Type pluginType) =>
        pluginType.GetCustomAttribute<PluginOrderAttribute>(false)?.Order ?? 0;

    /// <summary>Appends the non-null plugins returned by one assembly scan.</summary>
    /// <param name="plugins">The list that receives the plugins.</param>
    /// <param name="scannedPlugins">The plugins returned by the scan delegate.</param>
    private static void AddScannedPlugins(List<IPlugin> plugins, IEnumerable<IPlugin?> scannedPlugins)
    {
        // Scanners usually return an array or list; sizing the list once and indexing avoids the growth
        // copies and the enumerator that an unknown-length sequence costs.
        if (scannedPlugins is IReadOnlyList<IPlugin?> list)
        {
            var required = plugins.Count + list.Count;
            if (plugins.Capacity < required)
            {
                plugins.Capacity = required;
            }

            for (var index = 0; index < list.Count; index++)
            {
                AddIfNotNull(plugins, list[index]);
            }

            return;
        }

        foreach (var plugin in scannedPlugins)
        {
            AddIfNotNull(plugins, plugin);
        }
    }

    /// <summary>Appends a plugin unless the scan returned a null entry.</summary>
    /// <param name="plugins">The list that receives the plugin.</param>
    /// <param name="plugin">The scanned plugin, which may be null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddIfNotNull(List<IPlugin> plugins, IPlugin? plugin)
    {
        if (plugin is null)
        {
            return;
        }

        plugins.Add(plugin);
    }

    /// <summary>Appends every plugin a generated provider creates.</summary>
    /// <param name="plugins">The list that receives the plugins.</param>
    /// <param name="provider">The provider that creates the plugins.</param>
    private static void AddProvidedPlugins(List<IPlugin> plugins, IPluginProvider provider)
    {
        var count = provider.Count;
        var required = plugins.Count + count;
        if (plugins.Capacity < required)
        {
            plugins.Capacity = required;
        }

        for (var index = 0; index < count; index++)
        {
            plugins.Add(provider.CreatePlugin(index));
        }
    }

    /// <summary>Creates the plugins of every provider, sorted by their generated order.</summary>
    /// <param name="providers">The providers that create the plugins.</param>
    /// <returns>The plugins in configuration order.</returns>
    private static List<IPlugin> CreateProvidedPlugins(IPluginProvider[] providers)
    {
        ArgumentExceptionHelper.ThrowIfNull(providers);

        var count = 0;
        foreach (var provider in providers)
        {
            ArgumentExceptionHelper.ThrowIfNull(provider, nameof(providers));
            count += provider.Count;
        }

        var plugins = new List<IPlugin>(count);
        foreach (var provider in providers)
        {
            AddProvidedPlugins(plugins, provider);
        }

        if (count <= 1)
        {
            return plugins;
        }

        var orders = ArrayPool<int>.Shared.Rent(count);
        try
        {
            var start = 0;
            foreach (var provider in providers)
            {
                start = ReadProvidedOrders(provider, start, orders);
            }

            SortByPluginOrder(plugins, orders);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(orders);
        }

        return plugins;
    }

    /// <summary>Sorts scanned plugins by order, taking generated plugins' orders from their providers.</summary>
    /// <param name="plugins">The plugins to sort in place. Must hold at least two plugins.</param>
    /// <param name="providedRanges">Where each provider's plugins start, in list order, or null when no provider was found.</param>
    private static void SortScannedPlugins(List<IPlugin> plugins, List<ProvidedRange>? providedRanges)
    {
        var orders = ArrayPool<int>.Shared.Rent(plugins.Count);
        try
        {
            var start = 0;
            if (providedRanges is not null)
            {
                foreach (var range in providedRanges)
                {
                    ReadAttributeOrders(plugins, start, range.Start, orders);
                    start = ReadProvidedOrders(range.Provider, range.Start, orders);
                }
            }

            ReadAttributeOrders(plugins, start, plugins.Count, orders);
            SortByPluginOrder(plugins, orders);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(orders);
        }
    }

    /// <summary>Stores the generated orders of one provider's plugins.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="start">The position of the provider's first plugin.</param>
    /// <param name="orders">Receives the order of each plugin, by position.</param>
    /// <returns>The position after the provider's last plugin.</returns>
    private static int ReadProvidedOrders(IPluginProvider provider, int start, int[] orders)
    {
        var count = provider.Count;
        for (var index = 0; index < count; index++)
        {
            orders[start + index] = provider.GetOrder(index);
        }

        return start + count;
    }

    /// <summary>Stores the <see cref="PluginOrderAttribute"/> orders of a range of plugins.</summary>
    /// <param name="plugins">The plugins.</param>
    /// <param name="start">The position of the first plugin to read.</param>
    /// <param name="end">The position after the last plugin to read.</param>
    /// <param name="orders">Receives the order of each plugin, by position.</param>
    private static void ReadAttributeOrders(List<IPlugin> plugins, int start, int end, int[] orders)
    {
        for (var index = start; index < end; index++)
        {
            // Reading the attribute allocates, so instances of one type near each other share a read. A scan creates each
            // type once, so a lookup table would cost more than it saves, and the bound keeps many types from comparing all pairs.
            var pluginType = plugins[index].GetType();
            var previous = index - 1;
            var oldest = Math.Max(start, index - SameTypeLookback);
            while (previous >= oldest && plugins[previous].GetType() != pluginType)
            {
                previous--;
            }

            orders[index] = previous >= oldest ? orders[previous] : GetOrder(pluginType);
        }
    }

    /// <summary>Sorts plugins by their orders, keeping discovery order for equal values.</summary>
    /// <param name="plugins">The plugins to sort in place. Must hold at least two plugins.</param>
    /// <param name="orders">The order of each plugin, by position. May be longer than the list.</param>
    private static void SortByPluginOrder(List<IPlugin> plugins, int[] orders)
    {
        var count = plugins.Count;
        var distinctOrders = ArrayPool<int>.Shared.Rent(count);
        var source = ArrayPool<IPlugin>.Shared.Rent(count);
        try
        {
            var distinctCount = 0;
            var alreadySorted = true;
            var previousOrder = int.MinValue;
            for (var index = 0; index < count; index++)
            {
                var order = orders[index];
                source[index] = plugins[index];
                if ((index == 0 || order != previousOrder) && Array.IndexOf(distinctOrders, order, 0, distinctCount) < 0)
                {
                    distinctOrders[distinctCount] = order;
                    distinctCount++;
                }

                alreadySorted &= order >= previousOrder;
                previousOrder = order;
            }

            if (alreadySorted)
            {
                return;
            }

            // Plugins use a handful of order values, so one pass per value is cheaper than a general sort,
            // and scanning in discovery order keeps plugins with the same order in the order they were found.
            Array.Sort(distinctOrders, 0, distinctCount);
            var written = 0;
            for (var orderIndex = 0; orderIndex < distinctCount; orderIndex++)
            {
                var order = distinctOrders[orderIndex];
                for (var index = 0; index < count; index++)
                {
                    if (orders[index] != order)
                    {
                        continue;
                    }

                    plugins[written] = source[index];
                    written++;
                }
            }
        }
        finally
        {
            ArrayPool<IPlugin>.Shared.Return(source, clearArray: true);
            ArrayPool<int>.Shared.Return(distinctOrders);
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Configures the application with an explicit plugin instance.</summary>
        /// <param name="plugin">The plugin instance to configure.</param>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> or <paramref name="plugin"/> is null.</exception>
        /// <remarks>This method invokes the plugin immediately with the same context and service collection used by
        /// plugins discovered through ConfigurePlugins. Explicit plugin instances follow the caller's method call order,
        /// do not use <see cref="PluginOrderAttribute"/>, and repeated calls configure the supplied instance each time.
        /// The caller owns the plugin instance lifetime.</remarks>
        public IHostApplicationBuilder ConfigurePlugin(IPlugin plugin)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);
            ArgumentExceptionHelper.ThrowIfNull(plugin);

            plugin.ConfigureHost(hostBuilder, hostBuilder.Services);
            return hostBuilder;
        }

        /// <summary>Configures the application with every plugin the supplied generated providers create, without scanning or reflection.</summary>
        /// <param name="providers">The providers, usually supplied by the generated <c>ConfigureGeneratedPlugins</c> method.</param>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/>, <paramref name="providers"/> or one of the providers is null.</exception>
        /// <remarks>The plugins are created and configured straight away in <see cref="PluginOrderAttribute"/> order, keeping provider
        /// order for equal values.</remarks>
        public IHostApplicationBuilder ConfigurePluginProviders(params IPluginProvider[] providers)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            foreach (var plugin in CreateProvidedPlugins(providers))
            {
                plugin.ConfigureHost(hostBuilder, hostBuilder.Services);
            }

            return hostBuilder;
        }

        /// <summary>Configures plugins for the application by invoking the specified configuration action on the plugin builder.</summary>
        /// <param name="configurePlugin">An action that configures the plugin builder. The action receives the current plugin builder instance, or null
        /// if not available.</param>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance for chaining further configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method ensures that plugin scanning and loading are configured only once per host
        /// builder instance. Subsequent calls will reuse the existing plugin builder. The method is intended to be used as
        /// part of the application's startup configuration.</remarks>
        public IHostApplicationBuilder ConfigurePlugins(Action<IPluginBuilder?> configurePlugin)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            if (ConfigurePluginBuilder(hostBuilder.Properties, configurePlugin))
            {
                _ = ConfigurePluginScanAndLoad(hostBuilder);
            }

            return hostBuilder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Configures the host with an explicit plugin instance.</summary>
        /// <param name="plugin">The plugin instance to configure.</param>
        /// <returns>The same instance of <see cref="IHostBuilder"/> with the plugin configuration added.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> or <paramref name="plugin"/> is null.</exception>
        /// <remarks>This method registers the plugin in the host builder service configuration pipeline with the same
        /// context and service collection used by plugins discovered through ConfigurePlugins. Explicit plugin instances
        /// follow the caller's method call order, do not use <see cref="PluginOrderAttribute"/>, and repeated calls
        /// configure the supplied instance each time. The caller owns the plugin instance lifetime.</remarks>
        public IHostBuilder ConfigurePlugin(IPlugin plugin)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);
            ArgumentExceptionHelper.ThrowIfNull(plugin);

            return hostBuilder.ConfigureServices(plugin.ConfigureHost);
        }

        /// <summary>Configures the host with every plugin the supplied generated providers create, without scanning or reflection.</summary>
        /// <param name="providers">The providers, usually supplied by the generated <c>ConfigureGeneratedPlugins</c> method.</param>
        /// <returns>The same instance of <see cref="IHostBuilder"/> with the plugin configuration added.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/>, <paramref name="providers"/> or one of the providers is null.</exception>
        /// <remarks>The plugins are created straight away and registered in <see cref="PluginOrderAttribute"/> order, keeping provider
        /// order for equal values.</remarks>
        public IHostBuilder ConfigurePluginProviders(params IPluginProvider[] providers)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            foreach (var plugin in CreateProvidedPlugins(providers))
            {
                _ = hostBuilder.ConfigureServices(plugin.ConfigureHost);
            }

            return hostBuilder;
        }

        /// <summary>Configures plugin support for the specified host builder by invoking the provided configuration action.</summary>
        /// <param name="configurePlugin">An action that configures the plugin builder. The action receives the current plugin builder instance, or null
        /// if plugin support has not yet been initialized.</param>
        /// <returns>The same instance of <see cref="IHostBuilder"/> with plugin support configured.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method ensures that plugin support is configured only once for the host builder.
        /// Subsequent calls will reuse the existing plugin builder instance. Use this method to register or customize
        /// plugins before building the host.</remarks>
        public IHostBuilder ConfigurePlugins(Action<IPluginBuilder?> configurePlugin)
        {
            ArgumentExceptionHelper.ThrowIfNull(hostBuilder);

            if (ConfigurePluginBuilder(hostBuilder.Properties, configurePlugin))
            {
                _ = ConfigurePluginScanAndLoad(hostBuilder);
            }

            return hostBuilder;
        }
    }

    /// <summary>Provides assembly scanning and ordering for the configured plugin builder.</summary>
    /// <param name="pluginBuilder">The plugin builder that contains the assembly scanning delegate.</param>
    extension(IPluginBuilder pluginBuilder)
    {
        /// <summary>Scans the loaded assemblies and returns plugins in configured order.</summary>
        /// <param name="scannedAssemblies">The assemblies to scan.</param>
        /// <returns>The ordered plugins discovered from the loaded assemblies.</returns>
        internal List<IPlugin> GetOrderedPlugins(HashSet<Assembly> scannedAssemblies)
        {
            var plugins = new List<IPlugin>();
            List<ProvidedRange>? providedRanges = null;

            // A replaced scan delegate decides for itself how to read an assembly, so generated providers are only
            // used directly with the default scan, where they also supply each plugin's order without reflection.
            var useProviders = ReferenceEquals(pluginBuilder.AssemblyScanFunc, PluginBuilder.DefaultAssemblyScan);
            foreach (var assembly in scannedAssemblies)
            {
                if (useProviders)
                {
                    // Reading the exported types once serves both the provider lookup and the type scan it falls back to.
                    var exportedTypes = PluginScanner.GetExportedTypeArray(assembly);
                    if (PluginScanner.CreateGeneratedProvider(exportedTypes) is { } provider)
                    {
                        (providedRanges ??= [with(1)]).Add(new(provider, plugins.Count));
                        AddProvidedPlugins(plugins, provider);
                    }
                    else
                    {
                        PluginScanner.AddPlugins(plugins, exportedTypes);
                    }

                    continue;
                }

                var scannedPlugins = pluginBuilder.AssemblyScanFunc(assembly);
                if (scannedPlugins is null)
                {
                    continue;
                }

                AddScannedPlugins(plugins, scannedPlugins);
            }

            if (plugins.Count < 2)
            {
                return plugins;
            }

            SortScannedPlugins(plugins, providedRanges);
            return plugins;
        }
    }

    /// <summary>Configures the specified host builder to scan for and load plugins from predefined directories during application startup.</summary>
    /// <param name="hostBuilder">The host builder to configure for plugin scanning and loading. Must not be null.</param>
    /// <returns>The same instance of <see cref="IHostBuilder"/> with plugin scanning and loading configured.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IHostBuilder ConfigurePluginScanAndLoad(IHostBuilder hostBuilder) =>
        hostBuilder.ConfigureServices((hostBuilderContext, serviceCollection) =>
            ConfigurePlugins(
                hostBuilder.Properties,
                hostBuilderContext.HostingEnvironment.ContentRootPath,
                new(hostBuilderContext, serviceCollection)));

    /// <summary>Scans for and loads plugin assemblies into the application, configuring each discovered plugin with the provided host builder.</summary>
    /// <param name="hostBuilder">The application host builder used to configure services and environment settings for plugin discovery and
    /// initialization.</param>
    /// <returns>The same <see cref="IHostApplicationBuilder"/> instance, configured with any discovered plugins.</returns>
    private static IHostApplicationBuilder ConfigurePluginScanAndLoad(IHostApplicationBuilder hostBuilder)
    {
        ConfigurePlugins(
            hostBuilder.Properties,
            hostBuilder.Environment.ContentRootPath,
            new(hostBuilder, hostBuilder.Services));

        return hostBuilder;
    }

    /// <summary>Scans, loads, orders, and configures plugins from the configured plugin builder.</summary>
    /// <param name="properties">The host builder properties that contain plugin configuration state.</param>
    /// <param name="contentRootPath">The content root used when content-root scanning is enabled.</param>
    /// <param name="hostState">The host context and service collection passed to each discovered plugin.</param>
    /// <exception cref="InvalidOperationException">Thrown when no plugins are found and at least one is required.</exception>
    private static void ConfigurePlugins(IDictionary<object, object> properties, string contentRootPath, PluginHostState hostState)
    {
        _ = TryRetrievePluginBuilder(properties, out var pluginBuilder);
        AddContentRootScanDirectory(pluginBuilder, contentRootPath);

        // Without a scan directory nothing can be loaded, so skip building the assembly set and the plugin list.
        if (pluginBuilder.FrameworkDirectories.Count == 0 && pluginBuilder.PluginDirectories.Count == 0)
        {
            ThrowIfPluginsRequired(pluginBuilder);
            return;
        }

        var scannedAssemblies = LoadAssemblies(pluginBuilder);
        var plugins = pluginBuilder.GetOrderedPlugins(scannedAssemblies);

        if (plugins.Count == 0)
        {
            ThrowIfPluginsRequired(pluginBuilder);
        }

        foreach (var plugin in plugins)
        {
            plugin.ConfigureHost(hostState.HostContext, hostState.Services);
        }
    }

    /// <summary>Throws when the plugin builder requires at least one plugin.</summary>
    /// <param name="pluginBuilder">The plugin builder that holds the requirement.</param>
    /// <exception cref="InvalidOperationException">Thrown when at least one plugin is required.</exception>
    private static void ThrowIfPluginsRequired(IPluginBuilder pluginBuilder)
    {
        if (!pluginBuilder.FailIfNoPlugins)
        {
            return;
        }

        throw new InvalidOperationException("No plugins were found. Set FailIfNoPlugins=false to allow empty plugin sets.");
    }

    /// <summary>Adds the content root to the plugin scan directories when configured.</summary>
    /// <param name="pluginBuilder">The plugin builder to update.</param>
    /// <param name="contentRootPath">The content root path to add.</param>
    private static void AddContentRootScanDirectory(IPluginBuilder pluginBuilder, string contentRootPath)
    {
        if (!pluginBuilder.UseContentRoot)
        {
            return;
        }

        pluginBuilder.AddScanDirectories(contentRootPath);
    }

    /// <summary>Loads all configured framework and plugin assemblies.</summary>
    /// <param name="pluginBuilder">The plugin builder that contains scan configuration.</param>
    /// <returns>The loaded assemblies that should be scanned for plugins.</returns>
    private static HashSet<Assembly> LoadAssemblies(IPluginBuilder pluginBuilder)
    {
        var scannedAssemblies = new HashSet<Assembly>();
        LoadFrameworkAssemblies(pluginBuilder, scannedAssemblies);
        LoadPluginAssemblies(pluginBuilder, scannedAssemblies);
        return scannedAssemblies;
    }

    /// <summary>Loads configured framework assemblies into the default load context.</summary>
    /// <param name="pluginBuilder">The plugin builder that contains framework scan configuration.</param>
    /// <param name="scannedAssemblies">The set that receives loaded assemblies.</param>
    private static void LoadFrameworkAssemblies(IPluginBuilder pluginBuilder, HashSet<Assembly> scannedAssemblies)
    {
        foreach (var frameworkScanRoot in pluginBuilder.FrameworkDirectories)
        {
            foreach (var frameworkAssemblyPath in pluginBuilder.FrameworkMatcher.GetResultsInFullPath(frameworkScanRoot))
            {
                var frameworkAssemblyName = new AssemblyName(Path.GetFileNameWithoutExtension(frameworkAssemblyPath));
                if (AssemblyLoadContext.Default.TryGetAssembly(frameworkAssemblyName, out var alreadyLoadedAssembly))
                {
                    _ = scannedAssemblies.Add(alreadyLoadedAssembly!);
                    continue;
                }

                var loadedAssembly = AssemblyLoadContext.LoadFromAssemblyPath(frameworkAssemblyPath);
                _ = scannedAssemblies.Add(loadedAssembly);
            }
        }
    }

    /// <summary>Loads configured plugin assemblies into their plugin load contexts.</summary>
    /// <param name="pluginBuilder">The plugin builder that contains plugin scan configuration.</param>
    /// <param name="scannedAssemblies">The set that receives loaded assemblies.</param>
    private static void LoadPluginAssemblies(IPluginBuilder pluginBuilder, HashSet<Assembly> scannedAssemblies)
    {
        foreach (var pluginScanRootPath in pluginBuilder.PluginDirectories)
        {
            foreach (var pluginAssemblyPath in pluginBuilder.PluginMatcher.GetResultsInFullPath(pluginScanRootPath))
            {
                var pluginAssembly = LoadPlugin(pluginBuilder, pluginAssemblyPath);
                if (pluginAssembly is not null)
                {
                    _ = scannedAssemblies.Add(pluginAssembly);
                }
            }
        }
    }

    /// <summary>Loads a plugin assembly from the specified location using the provided plugin builder.</summary>
    /// <param name="pluginBuilder">An instance of <see cref="IPluginBuilder"/> used to validate and configure the plugin before loading.</param>
    /// <param name="pluginAssemblyLocation">The file path to the plugin assembly to load. Must refer to an existing file.</param>
    /// <returns>An <see cref="Assembly"/> representing the loaded plugin if successful; otherwise, <see langword="null"/> if the
    /// file does not exist, validation fails, or the assembly is already loaded.</returns>
    /// <remarks>The method performs validation on the plugin assembly before attempting to load it. If the
    /// assembly is already loaded in the default context, the method returns <see langword="null"/>.</remarks>
    private static Assembly? LoadPlugin(IPluginBuilder pluginBuilder, string pluginAssemblyLocation)
    {
        if (!File.Exists(pluginAssemblyLocation) || !pluginBuilder.ValidatePlugin(pluginAssemblyLocation))
        {
            return null;
        }

        var pluginName = Path.GetFileNameWithoutExtension(pluginAssemblyLocation);
        var pluginAssemblyName = new AssemblyName(pluginName);
        if (AssemblyLoadContext.Default.TryGetAssembly(pluginAssemblyName, out _))
        {
            return null;
        }

        var loadContext = new PluginLoadContext(pluginAssemblyLocation, pluginName);
        return loadContext.TryLoadFromAssemblyName(pluginAssemblyName);
    }

    /// <summary>Carries the host values that every discovered plugin is configured with.</summary>
    /// <param name="HostContext">The host builder context, or the application builder.</param>
    /// <param name="Services">The service collection the plugins register into.</param>
    private readonly record struct PluginHostState(object HostContext, IServiceCollection Services);

    /// <summary>The place of one generated provider's plugins in the scanned list.</summary>
    /// <param name="Provider">The provider, which knows its plugins' orders.</param>
    /// <param name="Start">The position of its first plugin.</param>
    private readonly record struct ProvidedRange(IPluginProvider Provider, int Start);
}
