// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Property tests for <see cref="HostBuilderPluginExtensions"/>.</summary>
public partial class ReactiveHostBuilderPluginExtensionsTests
{
    /// <summary>The number of plugin kinds with distinct ordering behaviour.</summary>
    private const int PropertyKindCount = 10;

    /// <summary>The number of scan result shapes.</summary>
    private const int PropertyShapeCount = 7;

    /// <summary>The scan result shape that returns a null sequence.</summary>
    private const int NullScanShape = 4;

    /// <summary>The scan result shape that returns an array.</summary>
    private const int ArrayScanShape = 0;

    /// <summary>The scan result shape that returns a list.</summary>
    private const int ListScanShape = 1;

    /// <summary>The scan result shape that returns a queue, which has no indexer.</summary>
    private const int QueueScanShape = 2;

    /// <summary>The scan result shape that returns a lazy iterator.</summary>
    private const int LazyScanShape = 3;

    /// <summary>The scan result shape that returns a read-only collection.</summary>
    private const int ReadOnlyScanShape = 5;

    /// <summary>The plugin kind ordered at the minimum int.</summary>
    private const int MinOrderKind = 0;

    /// <summary>The plugin kind ordered at 100.</summary>
    private const int HundredOrderKind = 5;

    /// <summary>The plugin kind without an order attribute.</summary>
    private const int UnorderedKind = 2;

    /// <summary>The id given to the unordered plugin in the minimum-order example.</summary>
    private const int UnorderedPluginId = 2;

    /// <summary>The largest number of entries one scan returns.</summary>
    private const int MaxScanEntries = 6;

    /// <summary>The largest number of scanned assemblies.</summary>
    private const int MaxScannedAssemblies = 4;

    /// <summary>The largest number of repeated ConfigurePlugins calls.</summary>
    private const int MaxConfigureCalls = 3;

    /// <summary>The largest number of null callbacks among the repeated calls.</summary>
    private const int MaxNullCallbacks = 2;

    /// <summary>The largest number of explicit plugins in one run.</summary>
    private const int MaxExplicitPlugins = 8;

    /// <summary>The largest number of times one explicit plugin is configured.</summary>
    private const int MaxRepeats = 5;

    /// <summary>The order each plugin kind is expected to sort at, written from the attributes on the nested plugin types.</summary>
    private static readonly int[] _kindOrders = [int.MinValue, -3, 0, 0, 5, 100, int.MaxValue, 0, 100, 0];

    /// <summary>Creates a plugin of each kind from a recorder.</summary>
    private static readonly Func<PluginRecorder, IPlugin>[] _kindFactories =
    [
        static recorder => new MinOrderPlugin(recorder),
        static recorder => new NegativePlugin(recorder),
        static recorder => new UnorderedPlugin(recorder),
        static recorder => new ExplicitZeroPlugin(recorder),
        static recorder => new FivePlugin(recorder),
        static recorder => new HundredPlugin(recorder),
        static recorder => new MaxOrderPlugin(recorder),
        static recorder => new SevenInheritorPlugin(recorder),
        static recorder => new EnumHighPlugin(recorder),
        static recorder => new DefaultAttributePlugin(recorder),
    ];

    /// <summary>The ids expected from scanning the minimum, hundred and unordered kinds in that order.</summary>
    private static readonly List<int> _minValueFirstExpectedIds = [0, 2, 1];

    /// <summary>Assemblies that stand in for scanned assemblies.</summary>
    private static readonly Assembly[] _assemblyPool =
    [
        typeof(object).Assembly,
        typeof(Uri).Assembly,
        typeof(HostBuilderPluginExtensions).Assembly,
        typeof(ReactiveHostBuilderPluginExtensionsTests).Assembly,
    ];

    /// <summary>The file name of the plugin assembly under test, which is always loaded and next to the test binaries.</summary>
    private static readonly string _frameworkFileName = $"{typeof(HostBuilderPluginExtensions).Assembly.GetName().Name}.dll";

    /// <summary>Generates one assembly's scan result with null entries and every sequence shape.</summary>
    private static readonly Gen<ScanSpec> _scanSpecs = Gen.Select(
        Gen.Int[0, PropertyShapeCount - 1],
        Gen.Int[0, PropertyKindCount - 1].Nullable().Array[0, MaxScanEntries],
        static (shape, kinds) => new ScanSpec(shape, kinds));

    /// <summary>Generates the inputs of the public configure path.</summary>
    private static readonly Gen<PublicPathInput> _publicPathInputs = Gen.Select(
        _scanSpecs,
        Gen.Bool,
        Gen.Int[1, MaxConfigureCalls],
        Gen.Int[0, MaxNullCallbacks],
        static (spec, failIfNone, callCount, nullCallbackCount) => new PublicPathInput(spec, failIfNone, callCount, nullCallbackCount));

    /// <summary>Verifies that the ordered plugins equal the scan results with nulls dropped and a stable sort by order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task GetOrderedPlugins_AnyScanResults_DropsNullsAndStableSortsByOrder() =>
        await Assert.That(static () => _scanSpecs.Array[0, MaxScannedAssemblies].Sample(static specs =>
        {
            List<int> log = new();
            HashSet<Assembly> assemblies = new();
            Dictionary<Assembly, IEnumerable<IPlugin?>?> scans = new();
            Dictionary<Assembly, List<ScannedEntry>> entriesByAssembly = new();
            var nextId = 0;
            for (var index = 0; index < specs.Length; index++)
            {
                var assembly = _assemblyPool[index];
                List<ScannedEntry> entries = new();
                _ = assemblies.Add(assembly);
                scans[assembly] = BuildScan(specs[index], log, ref nextId, entries);
                entriesByAssembly[assembly] = entries;
            }

            PluginBuilder builder = new() { AssemblyScanFunc = assembly => scans[assembly] };
            var actual = HostBuilderPluginExtensions.GetOrderedPlugins(builder, assemblies);

            List<ScannedEntry> discovered = new();
            foreach (var assembly in assemblies)
            {
                discovered.AddRange(entriesByAssembly[assembly]);
            }

            var expected = StableSortedIds(discovered);
            foreach (var plugin in actual)
            {
                plugin.ConfigureHost(string.Empty, null!);
            }

            return IdsEqual(log, expected);
        })).ThrowsNothing();

    /// <summary>Verifies that an unsorted scan whose first plugin is ordered at <see cref="int.MinValue"/> keeps that plugin.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task GetOrderedPlugins_FirstPluginAtMinValueAndUnsorted_KeepsEveryPlugin()
    {
        List<int> log = new();
        var assembly = typeof(object).Assembly;
        IPlugin?[] scan = [_kindFactories[MinOrderKind](new(0, log)), _kindFactories[HundredOrderKind](new(1, log)), _kindFactories[UnorderedKind](new(UnorderedPluginId, log))];
        PluginBuilder builder = new() { AssemblyScanFunc = _ => scan };

        var ordered = HostBuilderPluginExtensions.GetOrderedPlugins(builder, [assembly]);
        foreach (var plugin in ordered)
        {
            plugin.ConfigureHost(string.Empty, null!);
        }

        await Assert.That(IdsEqual(log, _minValueFirstExpectedIds)).IsTrue();
    }

    /// <summary>Verifies that ConfigurePlugins on an <see cref="IHostBuilder"/> configures scanned plugins once, in order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugins_HostBuilder_ConfiguresScannedPluginsOnceInOrder() =>
        await Assert.That(static () => _publicPathInputs.Sample(static input =>
            RunPublicPath(input, useApplicationBuilder: false))).ThrowsNothing();

    /// <summary>Verifies that ConfigurePlugins on an <see cref="IHostApplicationBuilder"/> configures scanned plugins once, in order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugins_HostApplicationBuilder_ConfiguresScannedPluginsOnceInOrder() =>
        await Assert.That(static () => _publicPathInputs.Sample(static input =>
            RunPublicPath(input, useApplicationBuilder: true))).ThrowsNothing();

    /// <summary>Verifies that explicit plugins on an <see cref="IHostBuilder"/> are configured in call order and ignore their order attribute.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugin_HostBuilder_ConfiguresInCallOrder() =>
        await Assert.That(static () => Gen.Int[0, PropertyKindCount - 1].Array[0, MaxExplicitPlugins].Sample(static kinds =>
        {
            List<int> log = new();
            HostBuilder hostBuilder = new();
            var returnedSame = true;
            for (var index = 0; index < kinds.Length; index++)
            {
                var plugin = _kindFactories[kinds[index]](new(index, log));
                returnedSame &= ReferenceEquals(hostBuilder.ConfigurePlugin(plugin), hostBuilder);
            }

            using var host = hostBuilder.Build();
            return returnedSame && IsCallOrder(log, kinds.Length);
        })).ThrowsNothing();

    /// <summary>Verifies that explicit plugins on an <see cref="IHostApplicationBuilder"/> are configured immediately, in call order.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugin_HostApplicationBuilder_ConfiguresImmediatelyInCallOrder() =>
        await Assert.That(static () => Gen.Int[0, PropertyKindCount - 1].Array[0, MaxExplicitPlugins].Sample(static kinds =>
        {
            List<int> log = new();
            var hostBuilder = Host.CreateEmptyApplicationBuilder(new());
            for (var index = 0; index < kinds.Length; index++)
            {
                var plugin = _kindFactories[kinds[index]](new(index, log));
                if (!ReferenceEquals(hostBuilder.ConfigurePlugin(plugin), hostBuilder) || log.Count != index + 1)
                {
                    return false;
                }
            }

            return IsCallOrder(log, kinds.Length);
        })).ThrowsNothing();

    /// <summary>Verifies that explicit plugins receive the application builder and its services.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugin_HostApplicationBuilder_PassesBuilderAndServices() =>
        await Assert.That(static () => Gen.Int[1, MaxRepeats].Sample(static repeats =>
        {
            var hostBuilder = Host.CreateEmptyApplicationBuilder(new());
            ContextCapturingPlugin plugin = new();
            for (var index = 0; index < repeats; index++)
            {
                _ = hostBuilder.ConfigurePlugin(plugin);
            }

            return plugin.CallCount == repeats && ReferenceEquals(plugin.Context, hostBuilder) && ReferenceEquals(plugin.Services, hostBuilder.Services);
        })).ThrowsNothing();

    /// <summary>Verifies that a repeated explicit plugin is configured once per call.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task ConfigurePlugin_RepeatedInstance_ConfiguresOncePerCall() =>
        await Assert.That(static () => Gen.Int[1, MaxRepeats].Sample(static repeats =>
        {
            ContextCapturingPlugin plugin = new();
            HostBuilder hostBuilder = new();
            for (var index = 0; index < repeats; index++)
            {
                _ = hostBuilder.ConfigurePlugin(plugin);
            }

            using var host = hostBuilder.Build();
            return plugin.CallCount == repeats && plugin.Context is HostBuilderContext && plugin.Services is not null;
        })).ThrowsNothing();

    /// <summary>Runs the public configure path and compares the configured plugin order with the model.</summary>
    /// <param name="input">The scan result, requirement flag and call counts.</param>
    /// <param name="useApplicationBuilder">True to use the application builder style, false for the host builder style.</param>
    /// <returns>True when the configured ids, callback count and failure behaviour match the model.</returns>
    private static bool RunPublicPath(PublicPathInput input, bool useApplicationBuilder)
    {
        List<int> log = new();
        List<ScannedEntry> entries = new();
        var nextId = 0;
        var scan = BuildScan(input.Spec, log, ref nextId, entries);
        var invoked = 0;
        var nullCalls = Math.Min(input.NullCallbackCount, input.CallCount - 1);
        var expected = StableSortedIds(entries);
        var expectFailure = expected.Count == 0 && input.FailIfNone;

        void ConfigureFirst(IPluginBuilder? builder)
        {
            invoked++;
            var pluginBuilder = builder!;
            pluginBuilder.AddScanDirectories(AppContext.BaseDirectory);
            pluginBuilder.IncludeFrameworks(_frameworkFileName);
            pluginBuilder.AssemblyScanFunc = _ => scan;
            pluginBuilder.RequirePlugins(input.FailIfNone);
        }

        void CountOnly(IPluginBuilder? builder) => invoked += builder is null ? 0 : 1;

        try
        {
            if (useApplicationBuilder)
            {
                var applicationBuilder = Host.CreateEmptyApplicationBuilder(new());
                _ = applicationBuilder.ConfigurePlugins(ConfigureFirst);
                for (var index = 1; index < input.CallCount; index++)
                {
                    _ = applicationBuilder.ConfigurePlugins(index <= nullCalls ? null! : CountOnly);
                }
            }
            else
            {
                HostBuilder hostBuilder = new();
                _ = hostBuilder.ConfigurePlugins(ConfigureFirst);
                for (var index = 1; index < input.CallCount; index++)
                {
                    _ = hostBuilder.ConfigurePlugins(index <= nullCalls ? null! : CountOnly);
                }

                using var host = hostBuilder.Build();
            }
        }
        catch (InvalidOperationException)
        {
            return expectFailure;
        }

        return !expectFailure && invoked == input.CallCount - nullCalls && IdsEqual(log, expected);
    }

    /// <summary>Sorts entries by their expected order, keeping scan order for ties, with a plain insertion sort.</summary>
    /// <param name="entries">The entries in scan order.</param>
    /// <returns>The ids in expected configuration order.</returns>
    private static List<int> StableSortedIds(List<ScannedEntry> entries)
    {
        List<ScannedEntry> sorted = new();
        foreach (var entry in entries)
        {
            var position = sorted.Count;
            while (position > 0 && _kindOrders[sorted[position - 1].Kind] > _kindOrders[entry.Kind])
            {
                position--;
            }

            sorted.Insert(position, entry);
        }

        List<int> ids = new();
        foreach (var entry in sorted)
        {
            ids.Add(entry.Id);
        }

        return ids;
    }

    /// <summary>Compares two id lists in order.</summary>
    /// <param name="actual">The ids that were observed.</param>
    /// <param name="expected">The ids the model expects.</param>
    /// <returns>True when both lists hold the same ids in the same order.</returns>
    private static bool IdsEqual(List<int> actual, List<int> expected)
    {
        if (actual.Count != expected.Count)
        {
            return false;
        }

        for (var index = 0; index < actual.Count; index++)
        {
            if (actual[index] != expected[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that a log holds 0, 1, 2 and so on up to the count.</summary>
    /// <param name="log">The configuration log.</param>
    /// <param name="count">The expected number of entries.</param>
    /// <returns>True when the log lists the ids in call order.</returns>
    private static bool IsCallOrder(List<int> log, int count)
    {
        if (log.Count != count)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (log[index] != index)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds one assembly's scan result and records the non-null entries the model expects.</summary>
    /// <param name="spec">The shape and entries to build.</param>
    /// <param name="log">The configuration log the plugins write to.</param>
    /// <param name="nextId">The next unused plugin id.</param>
    /// <param name="entries">Receives the non-null entries in scan order.</param>
    /// <returns>The scan result in the requested shape.</returns>
    private static IEnumerable<IPlugin?>? BuildScan(ScanSpec spec, List<int> log, ref int nextId, List<ScannedEntry> entries)
    {
        if (spec.Shape == NullScanShape)
        {
            return null;
        }

        var items = new IPlugin?[spec.Kinds.Length];
        for (var index = 0; index < items.Length; index++)
        {
            var kind = spec.Kinds[index];
            if (kind is null)
            {
                continue;
            }

            items[index] = _kindFactories[kind.Value](new(nextId, log));
            entries.Add(new(nextId, kind.Value));
            nextId++;
        }

        return spec.Shape switch
        {
            ArrayScanShape => items,
            ListScanShape => new List<IPlugin?>(items),
            QueueScanShape => new Queue<IPlugin?>(items),
            LazyScanShape => LazySequence(items),
            ReadOnlyScanShape => new ReadOnlyCollection<IPlugin?>(items),
            _ => new LinkedList<IPlugin?>(items),
        };
    }

    /// <summary>Returns the items as a sequence that can only be enumerated lazily and once.</summary>
    /// <param name="items">The items to yield.</param>
    /// <returns>A lazy sequence of the items.</returns>
    private static IEnumerable<IPlugin?> LazySequence(IPlugin?[] items)
    {
        foreach (var item in items)
        {
            yield return item;
        }
    }

    /// <summary>Describes one assembly's scan result.</summary>
    /// <param name="Shape">The sequence shape returned by the scan.</param>
    /// <param name="Kinds">The plugin kind of each entry, or null for a null entry.</param>
    private readonly record struct ScanSpec(int Shape, int?[] Kinds)
    {
        /// <inheritdoc />
        public override string ToString() => $"Shape {Shape}: [{string.Join(", ", Kinds)}]";
    }

    /// <summary>Describes one non-null scanned entry.</summary>
    /// <param name="Id">The plugin id.</param>
    /// <param name="Kind">The plugin kind.</param>
    private readonly record struct ScannedEntry(int Id, int Kind);

    /// <summary>Describes the inputs of the public configure path.</summary>
    /// <param name="Spec">The scan result for the single scanned assembly.</param>
    /// <param name="FailIfNone">Whether the builder requires at least one plugin.</param>
    /// <param name="CallCount">The number of ConfigurePlugins calls.</param>
    /// <param name="NullCallbackCount">How many of the extra calls pass a null callback.</param>
    private readonly record struct PublicPathInput(ScanSpec Spec, bool FailIfNone, int CallCount, int NullCallbackCount);

    /// <summary>A plugin that remembers what it was configured with.</summary>
    private sealed class ContextCapturingPlugin : IPlugin
    {
        /// <summary>Gets the number of times the plugin was configured.</summary>
        public int CallCount { get; private set; }

        /// <summary>Gets the context the plugin was last configured with.</summary>
        public object? Context { get; private set; }

        /// <summary>Gets the services the plugin was last configured with.</summary>
        public IServiceCollection? Services { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection)
        {
            CallCount++;
            Context = hostBuilderContext;
            Services = serviceCollection;
        }
    }

    /// <summary>A plugin ordered at <see cref="int.MinValue"/>.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(int.MinValue)]
    private sealed class MinOrderPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin ordered at -3.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(-3)]
    private sealed class NegativePlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin without an order attribute.</summary>
    /// <param name="recorder">The recorder.</param>
    private sealed class UnorderedPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin with an explicit zero order.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(0)]
    private sealed class ExplicitZeroPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin ordered at 5.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(5)]
    private sealed class FivePlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin ordered at 100.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(100)]
    private sealed class HundredPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin ordered at <see cref="int.MaxValue"/>.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(int.MaxValue)]
    private sealed class MaxOrderPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>An ordered base whose attribute is not inherited.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(7)]
    private abstract class SevenBasePlugin(PluginRecorder recorder) : IPlugin
    {
        /// <summary>Gets the recorder.</summary>
        protected PluginRecorder Recorder { get; } = recorder;

        /// <inheritdoc />
        public abstract void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection);
    }

    /// <summary>A plugin deriving from an ordered base, which therefore sorts at zero.</summary>
    /// <param name="recorder">The recorder.</param>
    private sealed class SevenInheritorPlugin(PluginRecorder recorder) : SevenBasePlugin(recorder)
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => Recorder.Record();
    }

    /// <summary>A plugin ordered by an enum value.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder(TestOrder.High)]
    private sealed class EnumHighPlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>A plugin with the parameterless order attribute.</summary>
    /// <param name="recorder">The recorder.</param>
    [PluginOrder]
    private sealed class DefaultAttributePlugin(PluginRecorder recorder) : IPlugin
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) => recorder.Record();
    }

    /// <summary>Appends a plugin id to a log when the plugin is configured.</summary>
    /// <param name="Id">The plugin id.</param>
    /// <param name="Log">The shared configuration log.</param>
    private sealed record PluginRecorder(int Id, List<int> Log)
    {
        /// <summary>Appends the id to the log.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Record() => Log.Add(Id);
    }
}
