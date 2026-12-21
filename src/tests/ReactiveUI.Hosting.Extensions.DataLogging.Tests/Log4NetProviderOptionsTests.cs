// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetProviderOptions"/>.</summary>
public sealed class Log4NetProviderOptionsTests
{
    /// <summary>The file name the parameterless constructor selects.</summary>
    private const string DefaultConfigFileName = "log4net.config";

    /// <summary>Provides the assemblies, and a missing assembly, a test may assign.</summary>
    private static readonly Assembly?[] _assemblies = [typeof(int).Assembly, typeof(Log4NetProviderOptionsTests).Assembly, null];

    /// <summary>Provides the logging event factories, and a missing factory, a test may assign.</summary>
    private static readonly ILog4NetLoggingEventFactory?[] _factories = [null, new NullLoggingEventFactory(), new NullLoggingEventFactory()];

    /// <summary>Provides the translators, and a missing translator, a test may assign.</summary>
    private static readonly ILog4NetLogLevelTranslator?[] _translators = [null, new Log4NetLogLevelTranslator(), new Log4NetLogLevelTranslator()];

    /// <summary>Provides every kind of assignment the options accept.</summary>
    private static readonly Gen<Assignment> _assignments = Gen.Select(
        Gen.Enum<OptionProperty>(),
        Gen.String[0, 8].Null(),
        Gen.Bool,
        Gen.Int[0, 2],
        static (property, text, flag, choice) => new Assignment(property, text, flag, choice));

    /// <summary>Identifies an options property an assignment changes.</summary>
    private enum OptionProperty
    {
        /// <summary>The <see cref="Log4NetProviderOptions.Name"/> property.</summary>
        Name = 0,

        /// <summary>The <see cref="Log4NetProviderOptions.Log4NetConfigFileName"/> property.</summary>
        ConfigFileName = 1,

        /// <summary>The <see cref="Log4NetProviderOptions.LoggerRepository"/> property.</summary>
        LoggerRepository = 2,

        /// <summary>The <see cref="Log4NetProviderOptions.OverrideCriticalLevelWith"/> property.</summary>
        OverrideCriticalLevelWith = 3,

        /// <summary>The <see cref="Log4NetProviderOptions.Watch"/> property.</summary>
        Watch = 4,

        /// <summary>The <see cref="Log4NetProviderOptions.ExternalConfigurationSetup"/> property.</summary>
        ExternalConfigurationSetup = 5,

        /// <summary>The <see cref="Log4NetProviderOptions.UseWebOrAppConfig"/> property.</summary>
        UseWebOrAppConfig = 6,

        /// <summary>The <see cref="Log4NetProviderOptions.ConfigurationAssembly"/> property.</summary>
        ConfigurationAssembly = 7,

        /// <summary>The <see cref="Log4NetProviderOptions.LoggingEventFactory"/> property.</summary>
        LoggingEventFactory = 8,

        /// <summary>The <see cref="Log4NetProviderOptions.LogLevelTranslator"/> property.</summary>
        LogLevelTranslator = 9,

        /// <summary>An addition to <see cref="Log4NetProviderOptions.PropertyOverrides"/>.</summary>
        AddPropertyOverride = 10,
    }

    /// <summary>Verifies every constructor stores the file name and watch flag it is given and leaves the other properties at their defaults.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructors_AnyFileNameAndWatch_StoreValuesAndKeepDefaults() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 16], Gen.Bool)
            .Sample(static pair => ConstructorsStoreValues(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies any sequence of assignments leaves each property holding its last assigned value and no other property changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AnyAssignmentSequence_MatchesPlainModel() =>
        await Assert.That(static () => Gen.Select(Gen.String[0, 16], Gen.Bool, _assignments.List)
            .Sample(static tuple => AssignmentsMatchModel(tuple.Item1, tuple.Item2, tuple.Item3))).ThrowsNothing();

    /// <summary>Checks the three constructors against the documented values.</summary>
    /// <param name="fileName">The configuration file name.</param>
    /// <param name="watch">The watch flag.</param>
    /// <returns>true when every constructor stores what it was given.</returns>
    private static bool ConstructorsStoreValues(string fileName, bool watch)
    {
        var both = new Log4NetProviderOptions(fileName, watch);
        var nameOnly = new Log4NetProviderOptions(fileName);
        var none = new Log4NetProviderOptions();
        var defaults = new OptionsSnapshot(string.Empty, string.Empty, null, string.Empty, false, false, false, null, null, null);

        return Snapshot(both) == defaults with { ConfigFileName = fileName, Watch = watch }
            && Snapshot(nameOnly) == defaults with { ConfigFileName = fileName }
            && Snapshot(none) == defaults with { ConfigFileName = DefaultConfigFileName }
            && both.PropertyOverrides.Count == 0
            && nameOnly.PropertyOverrides.Count == 0
            && none.PropertyOverrides.Count == 0;
    }

    /// <summary>Applies assignments to an options object and to a plain record, then compares them.</summary>
    /// <param name="fileName">The configuration file name the options start with.</param>
    /// <param name="watch">The watch flag the options start with.</param>
    /// <param name="assignments">The assignments to apply in order.</param>
    /// <returns>true when the options and the record agree after every assignment.</returns>
    private static bool AssignmentsMatchModel(string fileName, bool watch, List<Assignment> assignments)
    {
        var options = new Log4NetProviderOptions(fileName, watch);
        var overrides = options.PropertyOverrides;
        var model = new OptionsSnapshot(string.Empty, fileName, null, string.Empty, watch, false, false, null, null, null);
        var overrideCount = 0;

        foreach (var assignment in assignments)
        {
            if (assignment.Property == OptionProperty.AddPropertyOverride)
            {
                options.PropertyOverrides.Add(new());
                overrideCount++;
            }
            else
            {
                Apply(options, assignment);
                model = Apply(model, assignment);
            }

            if (Snapshot(options) != model
                || !ReferenceEquals(options.PropertyOverrides, overrides)
                || options.PropertyOverrides.Count != overrideCount)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies an assignment to an options object.</summary>
    /// <param name="options">The options to change.</param>
    /// <param name="assignment">The assignment to apply.</param>
    private static void Apply(Log4NetProviderOptions options, Assignment assignment)
    {
        switch (assignment.Property)
        {
            case OptionProperty.Name:
            {
                options.Name = assignment.Text ?? string.Empty;
                break;
            }

            case OptionProperty.ConfigFileName:
            {
                options.Log4NetConfigFileName = assignment.Text ?? string.Empty;
                break;
            }

            case OptionProperty.LoggerRepository:
            {
                options.LoggerRepository = assignment.Text;
                break;
            }

            case OptionProperty.OverrideCriticalLevelWith:
            {
                options.OverrideCriticalLevelWith = assignment.Text ?? string.Empty;
                break;
            }

            case OptionProperty.Watch:
            {
                options.Watch = assignment.Flag;
                break;
            }

            case OptionProperty.ExternalConfigurationSetup:
            {
                options.ExternalConfigurationSetup = assignment.Flag;
                break;
            }

            case OptionProperty.UseWebOrAppConfig:
            {
                options.UseWebOrAppConfig = assignment.Flag;
                break;
            }

            case OptionProperty.ConfigurationAssembly:
            {
                options.ConfigurationAssembly = _assemblies[assignment.Choice];
                break;
            }

            case OptionProperty.LoggingEventFactory:
            {
                options.LoggingEventFactory = _factories[assignment.Choice];
                break;
            }

            case OptionProperty.LogLevelTranslator:
            {
                options.LogLevelTranslator = _translators[assignment.Choice];
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Applies an assignment to the plain model.</summary>
    /// <param name="model">The model before the assignment.</param>
    /// <param name="assignment">The assignment to apply.</param>
    /// <returns>The model after the assignment.</returns>
    private static OptionsSnapshot Apply(OptionsSnapshot model, Assignment assignment) => assignment.Property switch
    {
        OptionProperty.Name => model with { Name = assignment.Text ?? string.Empty },
        OptionProperty.ConfigFileName => model with { ConfigFileName = assignment.Text ?? string.Empty },
        OptionProperty.LoggerRepository => model with { Repository = assignment.Text },
        OptionProperty.OverrideCriticalLevelWith => model with { OverrideCritical = assignment.Text ?? string.Empty },
        OptionProperty.Watch => model with { Watch = assignment.Flag },
        OptionProperty.ExternalConfigurationSetup => model with { External = assignment.Flag },
        OptionProperty.UseWebOrAppConfig => model with { UseWebOrAppConfig = assignment.Flag },
        OptionProperty.ConfigurationAssembly => model with { Assembly = _assemblies[assignment.Choice] },
        OptionProperty.LoggingEventFactory => model with { Factory = _factories[assignment.Choice] },
        OptionProperty.LogLevelTranslator => model with { Translator = _translators[assignment.Choice] },
        _ => model,
    };

    /// <summary>Reads every settable property of an options object into a record.</summary>
    /// <param name="options">The options to read.</param>
    /// <returns>The record holding the property values.</returns>
    private static OptionsSnapshot Snapshot(Log4NetProviderOptions options) => new(
        options.Name,
        options.Log4NetConfigFileName,
        options.LoggerRepository,
        options.OverrideCriticalLevelWith,
        options.Watch,
        options.ExternalConfigurationSetup,
        options.UseWebOrAppConfig,
        options.ConfigurationAssembly,
        options.LoggingEventFactory,
        options.LogLevelTranslator);

    /// <summary>Describes one assignment to an options property.</summary>
    /// <param name="Property">The property to assign.</param>
    /// <param name="Text">The text for a text property.</param>
    /// <param name="Flag">The value for a flag property.</param>
    /// <param name="Choice">The index into the pool of shared objects.</param>
    private readonly record struct Assignment(OptionProperty Property, string? Text, bool Flag, int Choice);

    /// <summary>Holds every settable property of the options.</summary>
    /// <param name="Name">The logger name.</param>
    /// <param name="ConfigFileName">The configuration file name.</param>
    /// <param name="Repository">The repository name.</param>
    /// <param name="OverrideCritical">The critical override text.</param>
    /// <param name="Watch">Whether the file is watched.</param>
    /// <param name="External">Whether log4net is configured externally.</param>
    /// <param name="UseWebOrAppConfig">Whether the application configuration is used.</param>
    /// <param name="Assembly">The configuration assembly.</param>
    /// <param name="Factory">The logging event factory.</param>
    /// <param name="Translator">The level translator.</param>
    private sealed record OptionsSnapshot(
        string Name,
        string ConfigFileName,
        string? Repository,
        string OverrideCritical,
        bool Watch,
        bool External,
        bool UseWebOrAppConfig,
        Assembly? Assembly,
        ILog4NetLoggingEventFactory? Factory,
        ILog4NetLogLevelTranslator? Translator);
}
