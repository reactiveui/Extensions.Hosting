// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.Hosting;
using ReactiveUI.Hosting.Extensions.PropertyChecks;
#if REACTIVE_SHIM
using ReactiveUI.Hosting.Extensions.Reactive.PluginService;
using ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
using ReactiveUI.Hosting.Extensions.PluginService;
using ReactiveUI.Hosting.Extensions.Plugins;
#endif

namespace ReactiveUI.Hosting.Extensions.PluginService.Platform.Tests;

/// <summary>Property checks for the argument, lifetime and configuration rules <see cref="ServiceHost"/> applies when it builds a host.</summary>
[NotInParallel]
public sealed class ServiceHostRunnerTests
{
    /// <summary>The longest key or value in a generated command line argument.</summary>
    private const int MaxWordLength = 12;

    /// <summary>The most arguments in a generated command line.</summary>
    private const int MaxArguments = 4;

    /// <summary>The weight of generated argument lists with no console switch.</summary>
    private const int PlainWeight = 2;

    /// <summary>The console switch.</summary>
    private const string ConsoleSwitch = "--console";

    /// <summary>The weight of generated content roots that are neither missing nor empty.</summary>
    private const int RootWeight = 4;

    /// <summary>No arguments.</summary>
    private static readonly string[] NoArguments = [];

    /// <summary>The console switch alone.</summary>
    private static readonly string[] ConsoleFirst = [ConsoleSwitch];

    /// <summary>The console switch in upper case.</summary>
    private static readonly string[] UpperConsoleFirst = ["--CONSOLE"];

    /// <summary>The console switch in mixed case, then another argument.</summary>
    private static readonly string[] MixedConsoleFirst = ["--Console", "x"];

    /// <summary>The console switch inside a longer word.</summary>
    private static readonly string[] ConsoleInsideWord = ["run--console"];

    /// <summary>A single dash instead of two.</summary>
    private static readonly string[] SingleDashConsole = ["-console"];

    /// <summary>The console switch after another argument.</summary>
    private static readonly string[] ConsoleAfterWord = ["x", ConsoleSwitch];

    /// <summary>The console switch after an empty argument.</summary>
    private static readonly string[] ConsoleAfterEmpty = [string.Empty, ConsoleSwitch];

    /// <summary>Gets content roots: missing, empty, and non-empty.</summary>
    private static Gen<string?> ContentRoots { get; } = Gen.Frequency(
        (1, Gen.OneOf(null, string.Empty)),
        (RootWeight, Gen.String.Where(static root => root.Length > 0).Select(static root => (string?)root)));

    /// <summary>Gets lower case words that are valid configuration keys and values.</summary>
    private static Gen<string> Words { get; } = Gen.String[Gen.Char['a', 'z'], 1, MaxWordLength];

    /// <summary>Gets argument lists, including ones that start with, contain or lack the console switch in any case.</summary>
    private static Gen<string[]> ArgumentLists { get; } = Gen.Frequency(
        (1, Gen.Const(NoArguments)),
        (1, Gen.OneOf(ConsoleFirst, UpperConsoleFirst, MixedConsoleFirst, ConsoleInsideWord, SingleDashConsole)),
        (1, Gen.OneOf(ConsoleAfterWord, ConsoleAfterEmpty)),
        (PlainWeight, Words.Array[1, MaxArguments]));

    /// <summary>Verifies service mode is chosen exactly when no debugger is attached and the first argument lacks the console switch in any case.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsServiceMode_AnyArgumentsAndDebugger_FollowsConsoleSwitchRule()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(ArgumentLists, Gen.Bool), static values => ServiceModeFollowsRule(values.Item1, values.Item2));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies exactly one of the two lifetime callbacks runs, the one the mode selects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureLifetime_AnyMode_RunsExactlyTheSelectedCallback()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, LifetimeCallbackFollowsMode);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the external builder callback is applied once when given, and its result is returned even when missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureExternal_AnyBuilderAndCallback_ReturnsTheCallbackResult()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Words.Null(), Gen.Bool, Gen.Bool),
            static values => ExternalCallbackFollowsRule(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies the content root is stored when given and rejected when missing or empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UseContentRoot_AnyRoot_StoresNonEmptyRootsAndRejectsOthers()
    {
        var samples = await PropertyRun.HoldsAsync(ContentRoots, ContentRootFollowsRule);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies a command line argument reaches the configuration of both builder kinds, and missing builders give a missing result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureConfiguration_AnyCommandLineValue_ReachesTheBuiltConfiguration()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Select(Words, Words), static pair => CommandLineReachesConfiguration(pair.Item1, pair.Item2), threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies logging configuration returns the builder it was given and a missing builder gives a missing result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigureLogging_AnyBuilder_ReturnsTheBuilderOrNull()
    {
        var samples = await PropertyRun.HoldsAsync(Gen.Bool, LoggingFollowsRule, threads: 1);

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Verifies plugin scanning never throws, adds the process directory once to each list, and includes plugins under the target runtime and namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigurePluginScanning_AnyLocationRuntimeAndNamespace_ScansTheProcessDirectory()
    {
        var samples = await PropertyRun.HoldsAsync(
            Gen.Select(Words.Null(), Words.Null(), Words),
            static values => ScanningFollowsRules(values.Item1, values.Item2, values.Item3));

        await Assert.That(samples).IsGreaterThan(0);
    }

    /// <summary>Compares the service mode decision with the rule written out plainly.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="debuggerAttached">Whether a debugger is attached.</param>
    /// <returns><see langword="true"/> when the decision follows the rule.</returns>
    private static bool ServiceModeFollowsRule(string[] args, bool debuggerAttached)
    {
        var firstIsConsole = args.Length > 0 && args[0].ToUpperInvariant().Contains("--CONSOLE", StringComparison.Ordinal);
        var expected = !debuggerAttached && !firstIsConsole;
        return ServiceHostRunner.Configuration.IsServiceMode(args, debuggerAttached) == expected;
    }

    /// <summary>Calls the lifetime selection and counts the callbacks.</summary>
    /// <param name="isService">Whether the mode is service mode.</param>
    /// <returns><see langword="true"/> when only the selected callback ran, once.</returns>
    private static bool LifetimeCallbackFollowsMode(bool isService)
    {
        var service = 0;
        var console = 0;
        ServiceHostRunner.Configuration.ConfigureLifetime(isService, () => service++, () => console++);
        return service == (isService ? 1 : 0) && console == (isService ? 0 : 1);
    }

    /// <summary>Applies the external callback to a builder.</summary>
    /// <param name="builder">The builder, or <see langword="null"/>.</param>
    /// <param name="hasCallback">Whether a callback is given.</param>
    /// <param name="callbackReturnsNull">Whether the callback returns no builder.</param>
    /// <returns><see langword="true"/> when the result and the callback calls follow the rule.</returns>
    private static bool ExternalCallbackFollowsRule(string? builder, bool hasCallback, bool callbackReturnsNull)
    {
        var calls = 0;
        string? seen = null;
        Func<string?, string?>? callback = hasCallback
            ? argument =>
            {
                calls++;
                seen = argument;
                return callbackReturnsNull ? null : $"{argument}!";
            }
            : null;
        var result = ServiceHostRunner.Configuration.ConfigureExternal(builder, callback);
        if (!hasCallback)
        {
            return calls == 0 && result == builder;
        }

        return calls == 1 && seen == builder && result == (callbackReturnsNull ? null : $"{builder}!");
    }

    /// <summary>Sets the content root on an application builder.</summary>
    /// <param name="root">The root to set.</param>
    /// <returns><see langword="true"/> when the root is stored or rejected as the rule says.</returns>
    private static bool ContentRootFollowsRule(string? root)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        if (string.IsNullOrEmpty(root))
        {
            return ThrownException.IsExactly<ArgumentNullException>(() => ServiceHostRunner.Configuration.UseContentRoot(builder, root!));
        }

        var returned = ServiceHostRunner.Configuration.UseContentRoot(builder, root);
        return ReferenceEquals(returned, builder) && builder.Configuration[HostDefaults.ContentRootKey] == root;
    }

    /// <summary>Passes a command line value through both builder kinds.</summary>
    /// <param name="key">The configuration key.</param>
    /// <param name="value">The configuration value.</param>
    /// <returns><see langword="true"/> when both builders read the value back and missing builders give a missing result.</returns>
    private static bool CommandLineReachesConfiguration(string key, string value)
    {
        string[] args = [$"--{key}={value}"];
        var applicationBuilder = Host.CreateEmptyApplicationBuilder(new());
        var applicationResult = ServiceHostRunner.Configuration.ConfigureApplicationConfiguration(applicationBuilder, args);
        var hostBuilder = new HostBuilder();
        var hostResult = ServiceHostRunner.Configuration.ConfigureHostConfiguration(hostBuilder, args);
        using var host = hostBuilder.Build();
        return ReferenceEquals(applicationResult, applicationBuilder)
            && applicationBuilder.Configuration[key] == value
            && ReferenceEquals(hostResult, hostBuilder)
            && host.Services.GetService(typeof(IConfiguration)) is IConfiguration configuration
            && configuration[key] == value
            && ServiceHostRunner.Configuration.ConfigureApplicationConfiguration(null, args) is null
            && ServiceHostRunner.Configuration.ConfigureHostConfiguration(null, args) is null;
    }

    /// <summary>Configures logging on both builder kinds.</summary>
    /// <param name="present">Whether the builders are given; otherwise they are missing.</param>
    /// <returns><see langword="true"/> when the builders are returned, or a missing result is given for missing builders.</returns>
    private static bool LoggingFollowsRule(bool present)
    {
        var applicationBuilder = present ? Host.CreateEmptyApplicationBuilder(new()) : null;
        var hostBuilder = present ? new HostBuilder() : null;
        return ReferenceEquals(ServiceHostRunner.Configuration.ConfigureApplicationLogging(applicationBuilder), applicationBuilder)
            && ReferenceEquals(ServiceHostRunner.Configuration.ConfigureHostLogging(hostBuilder), hostBuilder);
    }

    /// <summary>Configures plugin scanning on a recording builder and on a missing one.</summary>
    /// <param name="location">The executable location, or <see langword="null"/>.</param>
    /// <param name="targetRuntime">The target runtime, or <see langword="null"/>.</param>
    /// <param name="nameSpace">The plugin namespace.</param>
    /// <returns><see langword="true"/> when scanning follows the rules.</returns>
    private static bool ScanningFollowsRules(string? location, string? targetRuntime, string nameSpace)
    {
        ServiceHostRunner.Configuration.ConfigurePluginScanning(null, location, targetRuntime, nameSpace);
        var builder = new ScanRecordingPluginBuilder();
        ServiceHostRunner.Configuration.ConfigurePluginScanning(builder, location, targetRuntime, nameSpace);
        var baseDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory));
        var runtime = targetRuntime ?? Path.GetFileName(location);
        var matches = runtime is null || builder.PluginMatcher.Match($"Plugins/{runtime}/{nameSpace}.Thing.dll").HasMatches;
        return builder.PluginDirectories.Count == 1
            && builder.FrameworkDirectories.Count == 1
            && Path.TrimEndingDirectorySeparator(builder.PluginDirectories[0]) == baseDirectory
            && Path.TrimEndingDirectorySeparator(builder.FrameworkDirectories[0]) == baseDirectory
            && matches;
    }
}
