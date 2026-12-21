// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using CsCheck;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Property checks for <see cref="ServiceHost"/> over a recorded runtime that never runs the host.</summary>
[NotInParallel]
public sealed class ServiceHostTests
{
    /// <summary>The number of samples for the properties that build a full host.</summary>
    private const int HostIterations = 30;

    /// <summary>The console switch.</summary>
    private const string ConsoleSwitch = "--console";

    /// <summary>The highest create overload index.</summary>
    private const int LastOverload = 3;

    /// <summary>The index of the short host application overload.</summary>
    private const int ShortApplicationOverload = 2;

    /// <summary>The index of the full generic host overload.</summary>
    private const int FullHostOverload = 1;

    /// <summary>No arguments.</summary>
    private static readonly string[] NoArguments = [];

    /// <summary>The console switch alone.</summary>
    private static readonly string[] ConsoleArguments = [ConsoleSwitch];

    /// <summary>The console switch in upper case.</summary>
    private static readonly string[] UpperConsoleArguments = ["--CONSOLE"];

    /// <summary>The console switch after another argument.</summary>
    private static readonly string[] LateConsoleArguments = ["start", ConsoleSwitch];

    /// <summary>A key and value that are not the console switch.</summary>
    private static readonly string[] KeyValueArguments = ["--key", "value"];

    /// <summary>Gets the argument arrays the service host sees, in service and console mode.</summary>
    private static Gen<string[]> ArgumentSets { get; } = Gen.OneOf(NoArguments, ConsoleArguments, UpperConsoleArguments, LateConsoleArguments, KeyValueArguments);

    /// <summary>Gets the plugin namespaces to scan.</summary>
    private static Gen<string> Namespaces { get; } = Gen.OneOf("Extensions.Hosting", "Plugin", "Acme.Plugins", string.Empty);

    /// <summary>Gets target runtime names, including none.</summary>
    private static Gen<string?> Runtimes { get; } = Gen.OneOf("net10.0", "net48", "test-runtime", null);

    /// <summary>Verifies every create overload rejects a missing entry type before building anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_NullEntryType_ThrowsArgumentNullExceptionForEveryOverload()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(ArgumentSets, Namespaces, Runtimes), static values => NullTypeIsRejected(values.Item1, values.Item2, values.Item3), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies every create overload builds one host, runs it once, calls the supplied callbacks once, chooses the lifetime from the arguments and sets the logger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_AnyOverloadAndArguments_BuildsAndRunsOneHost()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Gen.Int[0, LastOverload], ArgumentSets, Gen.Bool, Gen.Bool, Namespaces, Runtimes),
            static values => CreateRunsOneHostAsync(new(values.Item1, values.Item2, values.Item3, values.Item4, values.Item5, values.Item6)),
            threads: 1,
            iterations: HostIterations);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Checks the four create overloads reject a missing type.</summary>
    /// <param name="args">The arguments to pass.</param>
    /// <param name="nameSpace">The plugin namespace to pass.</param>
    /// <param name="targetRuntime">The target runtime to pass.</param>
    /// <returns><see langword="true"/> when each overload throws <see cref="ArgumentNullException"/>.</returns>
    private static bool NullTypeIsRejected(string[] args, string nameSpace, string? targetRuntime)
    {
        using var runtime = new RecordingServiceHostRuntime();
        using (ServiceHost.UseRuntime(runtime))
        {
            return ThrownException.IsExactly<ArgumentNullException>(() => ServiceHost.Create(null!, args))
                && ThrownException.IsExactly<ArgumentNullException>(() => ServiceHost.Create(null!, args, null, null, nameSpace, targetRuntime))
                && ThrownException.IsExactly<ArgumentNullException>(() => ServiceHost.CreateApplication(null!, args))
                && ThrownException.IsExactly<ArgumentNullException>(() => ServiceHost.CreateApplication(null!, args, null, null, nameSpace, targetRuntime))
                && runtime.Hosts.Count == 0;
        }
    }

    /// <summary>Calls the overload the plan selects and compares the result with the rules.</summary>
    /// <param name="plan">Which overload and arguments to use.</param>
    /// <returns><see langword="true"/> when the outcome follows the rules.</returns>
    private static async Task<bool> CreateRunsOneHostAsync(CreatePlan plan)
    {
        var originalDirectory = Directory.GetCurrentDirectory();
        using var runtime = new RecordingServiceHostRuntime();
        var counters = new CallbackCounters();
        try
        {
            using (ServiceHost.UseRuntime(runtime))
            {
                await Invoke(plan, counters);
            }

            return runtime.Hosts.Count == 1 && CallbacksMatch(plan, counters, runtime.Hosts[0]) && HostMatches(plan, runtime.Hosts[0]);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
        }
    }

    /// <summary>Checks the callbacks ran as often as the plan supplied them, and saw the built host.</summary>
    /// <param name="plan">The plan that was run.</param>
    /// <param name="counters">The counters the callbacks updated.</param>
    /// <param name="host">The host the runtime was given.</param>
    /// <returns><see langword="true"/> when the callbacks match the plan.</returns>
    private static bool CallbacksMatch(CreatePlan plan, CallbackCounters counters, IHost host)
    {
        var builderCalls = plan.IsFull && plan.WithBuilderCallback ? 1 : 0;
        var hostCalls = plan.IsFull && plan.WithConfigureHost ? 1 : 0;
        return counters.HostBuilderCalls == builderCalls
            && counters.ConfigureHostCalls == hostCalls
            && ReferenceEquals(counters.ConfiguredHost, hostCalls == 1 ? host : null);
    }

    /// <summary>Checks the built host has the lifetime, logger and content directory the arguments select.</summary>
    /// <param name="plan">The plan that was run.</param>
    /// <param name="host">The host the runtime was given.</param>
    /// <returns><see langword="true"/> when the host matches the arguments.</returns>
    private static bool HostMatches(CreatePlan plan, IHost host)
    {
        var expectsService = !Debugger.IsAttached && (plan.Args.Length == 0 || !plan.Args[0].Contains(ConsoleSwitch, StringComparison.OrdinalIgnoreCase));
        return (host.Services.GetRequiredService<IHostLifetime>() is ServiceBaseLifetime) == expectsService
            && host.Services.GetRequiredService<DefaultLogger>() is not null
            && ServiceHost.Logger is not null
            && (!expectsService || PathsMatch(Directory.GetCurrentDirectory(), AppContext.BaseDirectory));
    }

    /// <summary>Calls the overload the plan selects.</summary>
    /// <param name="plan">Which overload and arguments to use.</param>
    /// <param name="counters">The counters the callbacks update.</param>
    /// <returns>A task that completes when the create call completes.</returns>
    private static Task Invoke(CreatePlan plan, CallbackCounters counters)
    {
        var type = typeof(ServiceHostTests);
        Action<IHost>? configureHost = plan.WithConfigureHost ? counters.RecordConfiguredHost : null;
        return plan.Overload switch
        {
            0 => ServiceHost.Create(type, plan.Args),
            FullHostOverload => ServiceHost.Create(type, plan.Args, plan.WithBuilderCallback ? counters.CountHostBuilder : null, configureHost, plan.NameSpace, plan.TargetRuntime),
            ShortApplicationOverload => ServiceHost.CreateApplication(type, plan.Args),
            _ => ServiceHost.CreateApplication(type, plan.Args, plan.WithBuilderCallback ? counters.CountApplicationBuilder : null, configureHost, plan.NameSpace, plan.TargetRuntime),
        };
    }

    /// <summary>Compares two directories after resolving and trimming them.</summary>
    /// <param name="left">The first path.</param>
    /// <param name="right">The second path.</param>
    /// <returns><see langword="true"/> when both name the same directory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool PathsMatch(string left, string right) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)), StringComparison.OrdinalIgnoreCase);

    /// <summary>Counts how many times each callback ran.</summary>
    private sealed class CallbackCounters
    {
        /// <summary>Gets how many times the builder callback ran.</summary>
        public int HostBuilderCalls { get; private set; }

        /// <summary>Gets how many times the host callback ran.</summary>
        public int ConfigureHostCalls { get; private set; }

        /// <summary>Gets the host the host callback was given.</summary>
        public IHost? ConfiguredHost { get; private set; }

        /// <summary>Counts a generic host builder callback and returns its argument.</summary>
        /// <param name="builder">The builder.</param>
        /// <returns>The same builder.</returns>
        public IHostBuilder? CountHostBuilder(IHostBuilder? builder)
        {
            HostBuilderCalls++;
            return builder;
        }

        /// <summary>Counts a host application builder callback and returns its argument.</summary>
        /// <param name="builder">The builder.</param>
        /// <returns>The same builder.</returns>
        public IHostApplicationBuilder? CountApplicationBuilder(IHostApplicationBuilder? builder)
        {
            HostBuilderCalls++;
            return builder;
        }

        /// <summary>Records the host the host callback was given.</summary>
        /// <param name="host">The built host.</param>
        public void RecordConfiguredHost(IHost host)
        {
            ConfigureHostCalls++;
            ConfiguredHost = host;
        }
    }

    /// <summary>One generated call to a create overload.</summary>
    /// <param name="Overload">0 and 2 are the short overloads; 1 and 3 are the full ones.</param>
    /// <param name="Args">The arguments to pass.</param>
    /// <param name="WithBuilderCallback">Whether the full overload gets a builder callback.</param>
    /// <param name="WithConfigureHost">Whether the full overload gets a host callback.</param>
    /// <param name="NameSpace">The plugin namespace to pass.</param>
    /// <param name="TargetRuntime">The target runtime to pass.</param>
    private sealed record CreatePlan(int Overload, string[] Args, bool WithBuilderCallback, bool WithConfigureHost, string NameSpace, string? TargetRuntime)
    {
        /// <summary>Gets a value indicating whether the plan uses a full overload.</summary>
        public bool IsFull => Overload is FullHostOverload or LastOverload;
    }
}
