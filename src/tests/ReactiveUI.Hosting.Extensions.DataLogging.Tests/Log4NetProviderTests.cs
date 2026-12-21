// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Xml;
using CsCheck;
using log4net;
using log4net.Core;
using log4net.Repository.Hierarchy;

namespace ReactiveUI.Hosting.Extensions.DataLogging.Tests;

/// <summary>Property checks for <see cref="Log4NetProvider"/> construction, validation and configuration.</summary>
public sealed partial class Log4NetProviderTests
{
    /// <summary>The configuration file that is copied beside the test assembly.</summary>
    private const string ConfigFileName = "log4net.config";

    /// <summary>The largest number of overrides a generated option combination holds.</summary>
    private const int MaxOverrides = 2;

    /// <summary>The XPath of the level of the root logger in the configuration file.</summary>
    private const string RootLevelPath = "/log4net/root/level";

    /// <summary>Provides a configuration document with several elements the override paths can reach.</summary>
    private const string TemplateXml =
        "<log4net><root><level value=\"ALL\"/><appender-ref ref=\"A\"/></root>"
        + "<appender name=\"A\" type=\"T\"><param name=\"p\" value=\"v\"/><param name=\"q\" value=\"w\"/></appender>"
        + "<logger name=\"L\"><level value=\"INFO\"/></logger></log4net>";

    /// <summary>The file names a test may supply; the last one names a file that exists.</summary>
    private static readonly string?[] _fileNames = [null, string.Empty, " ", "\t", ConfigFileName];

    /// <summary>The paths an override may select, including paths that match nothing and paths that match several elements.</summary>
    private static readonly string[] _overridePaths =
    [
        RootLevelPath,
        "/log4net/appender",
        "/log4net/appender/param",
        "//param",
        "/log4net/logger[@name='L']/level",
        "/missing",
        "/log4net",
        "//level",
    ];

    /// <summary>The attribute names an override may set; some differ from existing names only by letter case.</summary>
    private static readonly string[] _attributeNames = ["value", "VALUE", "Value", "name", "extra", "EXTRA"];

    /// <summary>Generates option combinations without the one that would start a file watcher.</summary>
    private static readonly Gen<OptionsCase> _optionCases = Gen.Select(
        Gen.Int[0, _fileNames.Length - 1],
        Gen.Bool,
        Gen.Bool,
        Gen.Bool,
        Gen.Int[0, MaxOverrides],
        Gen.Int[0, 7],
        static (nameChoice, web, external, watch, overrides, nullChoice) => OptionsCase.Create(nameChoice, web, external, watch, overrides, nullChoice == 0));

    /// <summary>Generates overrides that touch the document.</summary>
    private static readonly Gen<NodeInfo> _nodeInfos = Gen.Select(
        Gen.Int[0, _overridePaths.Length - 1],
        Gen.String[1, 3].Null(),
        Gen.Select(Gen.Int[0, _attributeNames.Length - 1], Gen.String[0, 3]).List[0, 3],
        static (path, content, attributes) => CreateNode(_overridePaths[path], content, attributes));

    /// <summary>Generates overrides that set an attribute of the root level.</summary>
    private static readonly Gen<List<(int Name, int Level)>> _rootLevelAttributes = Gen.Select(
        Gen.Int[0, _attributeNames.Length - 1],
        Gen.Int[0, Log4NetLevelModel.AllLevels.Count - 1]).List[0, 3];

    /// <summary>Identifies how the configuration file name is written.</summary>
    private enum FileSpelling
    {
        /// <summary>The bare file name.</summary>
        Plain = 0,

        /// <summary>The file name after a current directory marker.</summary>
        Dotted = 1,

        /// <summary>The file name reached through a child and parent directory pair.</summary>
        ThroughParent = 2,

        /// <summary>The absolute path of a copy in another directory.</summary>
        Absolute = 3,
    }

    /// <summary>Verifies options are validated before anything is configured, in the documented order, and a valid provider creates its repository.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_AnyOptions_ValidatesInOrderAndCreatesRepository() =>
        await Assert.That(static () => _optionCases.Sample(ConstructorFollowsRules)).ThrowsNothing();

    /// <summary>Verifies the configuration file is found from any relative or absolute spelling and its overrides decide the level of the root logger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_AnyFileSpellingAndOverrides_ConfiguresRootLevel() =>
        await Assert.That(static () => Gen.Select(Gen.Enum<FileSpelling>(), _rootLevelAttributes)
            .Sample(static pair => FileConfiguresRootLevel(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies a configuration file that does not exist is reported as an input and output error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_MissingConfigFile_ThrowsIoException() =>
        await Assert.That(static () => Gen.Select(Gen.Bool, Gen.String[Gen.Char.AlphaNumeric, 1, 4])
            .Sample(static pair => MissingFileThrows(pair.Item1, pair.Item2))).ThrowsNothing();

    /// <summary>Verifies the overrides change only the elements their paths select, set attributes without regard to letter case and leave the source document unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateNodesWithOverridingValues_AnyOverrides_MatchesDocumentModel() =>
        await Assert.That(static () => _nodeInfos.List[0, 4].Sample(OverridesMatchModel)).ThrowsNothing();

    /// <summary>Verifies a whitespace-only content override is kept instead of being dropped when the document is converted back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateNodesWithOverridingValues_WhitespaceOnlyContent_IsKept()
    {
        var source = new XmlDocument { XmlResolver = null };
        source.LoadXml(TemplateXml);
        var node = new NodeInfo { XPath = "/log4net/appender/param", NodeContent = " " };

        var actual = Log4NetProvider.UpdateNodesWithOverridingValues(source, [node]);

        await Assert.That(actual.SelectSingleNode("/log4net/appender/param")!.InnerText).IsEqualTo(" ");
    }

    /// <summary>Checks the validation rules of the constructor.</summary>
    /// <param name="optionsCase">The options to build.</param>
    /// <returns>true when the constructor behaves as documented.</returns>
    private static bool ConstructorFollowsRules(OptionsCase optionsCase)
    {
        var repositoryName = $"provider-{Guid.NewGuid():N}";
        var options = optionsCase.NullOptions ? null : optionsCase.ToOptions(repositoryName);
        Log4NetProvider? provider = null;
        var thrown = Record(() => provider = new(options!));
        try
        {
            return thrown?.GetType() == optionsCase.ExpectedException() && (thrown is not null || RepositoryMatches(optionsCase, repositoryName, provider!));
        }
        finally
        {
            provider?.Dispose();
        }
    }

    /// <summary>Checks the repository a successful construction created.</summary>
    /// <param name="optionsCase">The options that were used.</param>
    /// <param name="repositoryName">The repository name.</param>
    /// <param name="provider">The provider.</param>
    /// <returns>true when the repository exists and holds the configuration the options select.</returns>
    private static bool RepositoryMatches(OptionsCase optionsCase, string repositoryName, Log4NetProvider provider)
    {
        var hierarchy = (Hierarchy)LogManager.GetRepository(repositoryName);
        var expected = optionsCase.UsesFile ? Level.All : Level.Debug;
        return Equals(hierarchy.Root.Level, expected) && provider.ExternalScopeProvider is not null;
    }

    /// <summary>Checks a configuration file spelling and its overrides.</summary>
    /// <param name="spelling">Selects how the file name is written.</param>
    /// <param name="attributes">The override attributes to set on the root level, in order.</param>
    /// <returns>true when the root level is the last one an override set, or the file's level when none did.</returns>
    private static bool FileConfiguresRootLevel(FileSpelling spelling, List<(int Name, int Level)> attributes)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"log4net-config-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var copy = Path.Combine(directory, ConfigFileName);
            File.Copy(Path.Combine(AppContext.BaseDirectory, ConfigFileName), copy);
            var repositoryName = $"provider-{Guid.NewGuid():N}";
            var options = new Log4NetProviderOptions(SpellFile(spelling, copy)) { LoggerRepository = repositoryName };
            options.PropertyOverrides.Add(CreateRootLevelOverride(attributes));

            using var provider = new Log4NetProvider(options);
            return Equals(((Hierarchy)LogManager.GetRepository(repositoryName)).Root.Level, ExpectedRootLevel(attributes));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Writes the file name in one of several ways.</summary>
    /// <param name="spelling">Selects the way.</param>
    /// <param name="copy">The absolute path of a copy of the file in another directory.</param>
    /// <returns>The file name.</returns>
    private static string SpellFile(FileSpelling spelling, string copy) => spelling switch
    {
        FileSpelling.Plain => ConfigFileName,
        FileSpelling.Dotted => $".{Path.DirectorySeparatorChar}{ConfigFileName}",
        FileSpelling.ThroughParent => $"sub{Path.DirectorySeparatorChar}..{Path.DirectorySeparatorChar}{ConfigFileName}",
        _ => copy,
    };

    /// <summary>Creates the override that sets attributes of the root level.</summary>
    /// <param name="attributes">The attribute names and level indexes in order.</param>
    /// <returns>The override.</returns>
    private static NodeInfo CreateRootLevelOverride(List<(int Name, int Level)> attributes)
    {
        var node = new NodeInfo { XPath = RootLevelPath };
        foreach (var (name, level) in attributes)
        {
            node.Attributes[_attributeNames[name]] = Log4NetLevelModel.AllLevels[level].Name;
        }

        return node;
    }

    /// <summary>Computes the level the root logger must end with.</summary>
    /// <param name="attributes">The attribute names and level indexes in order.</param>
    /// <returns>The last level set through the attribute that holds the level, or the level of the file.</returns>
    private static Level ExpectedRootLevel(List<(int Name, int Level)> attributes)
    {
        var byName = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, level) in attributes)
        {
            byName[_attributeNames[name]] = level;
        }

        var expected = Level.All;
        foreach (var pair in byName)
        {
            if (string.Equals(pair.Key, "value", StringComparison.OrdinalIgnoreCase))
            {
                expected = Log4NetLevelModel.AllLevels[pair.Value];
            }
        }

        return expected;
    }

    /// <summary>Checks a missing configuration file is reported.</summary>
    /// <param name="absolute">Whether the path is absolute.</param>
    /// <param name="stem">The file name stem.</param>
    /// <returns>true when the constructor throws an input and output error.</returns>
    private static bool MissingFileThrows(bool absolute, string stem)
    {
        var name = $"missing-{stem}-{Guid.NewGuid():N}.config";
        var path = absolute ? Path.Combine(Path.GetTempPath(), name) : name;
        var options = new Log4NetProviderOptions(path) { LoggerRepository = $"provider-{Guid.NewGuid():N}" };

        return Record(() => new Log4NetProvider(options).Dispose()) is IOException;
    }

    /// <summary>Checks the override application against a plain document model.</summary>
    /// <param name="overrides">The overrides to apply in order.</param>
    /// <returns>true when the result equals the model and the source is unchanged.</returns>
    private static bool OverridesMatchModel(List<NodeInfo> overrides)
    {
        var source = new XmlDocument { XmlResolver = null };
        source.LoadXml(TemplateXml);
        var model = new XmlDocument { XmlResolver = null, PreserveWhitespace = true };
        model.LoadXml(TemplateXml);

        var actual = Log4NetProvider.UpdateNodesWithOverridingValues(source, overrides);
        foreach (var node in overrides)
        {
            ApplyToModel(model, node);
        }

        return actual.DocumentElement!.OuterXml == model.DocumentElement!.OuterXml && source.DocumentElement!.OuterXml == XmlOf(TemplateXml);
    }

    /// <summary>Applies one override to the plain document model.</summary>
    /// <param name="model">The document to change.</param>
    /// <param name="node">The override.</param>
    private static void ApplyToModel(XmlDocument model, NodeInfo node)
    {
        if (model.SelectSingleNode(node.XPath!) is not XmlElement element)
        {
            return;
        }

        if (node.NodeContent is not null)
        {
            element.InnerText = node.NodeContent;
        }

        foreach (var pair in node.Attributes)
        {
            SetAttributeIgnoringCase(element, pair.Key, pair.Value);
        }
    }

    /// <summary>Sets an attribute, reusing an existing attribute whose name differs only by letter case.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The attribute value.</param>
    private static void SetAttributeIgnoringCase(XmlElement element, string name, string value)
    {
        foreach (XmlAttribute attribute in element.Attributes)
        {
            if (!string.Equals(attribute.LocalName, name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            attribute.Value = value;
            return;
        }

        element.SetAttribute(name, value);
    }

    /// <summary>Reads the outer XML of the root element of a document text.</summary>
    /// <param name="text">The document text.</param>
    /// <returns>The outer XML.</returns>
    private static string XmlOf(string text)
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml(text);
        return document.DocumentElement!.OuterXml;
    }

    /// <summary>Creates an override from generated parts.</summary>
    /// <param name="path">The XPath.</param>
    /// <param name="content">The new text content, or null to keep the content.</param>
    /// <param name="attributes">The attribute name indexes and values.</param>
    /// <returns>The override.</returns>
    private static NodeInfo CreateNode(string path, string? content, List<(int Name, string Value)> attributes)
    {
        var node = new NodeInfo { XPath = path, NodeContent = content };
        foreach (var (name, value) in attributes)
        {
            node.Attributes[_attributeNames[name]] = value;
        }

        return node;
    }

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception thrown, or null.</returns>
    private static Exception? Record(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Describes a combination of options.</summary>
    /// <param name="NameChoice">Selects the configuration file name from <see cref="_fileNames"/>.</param>
    /// <param name="Web">Whether the application configuration is used.</param>
    /// <param name="External">Whether log4net is configured externally.</param>
    /// <param name="Watch">Whether the file is watched.</param>
    /// <param name="Overrides">The number of overrides.</param>
    /// <param name="NullOptions">Whether the options are missing.</param>
    private sealed record OptionsCase(int NameChoice, bool Web, bool External, bool Watch, int Overrides, bool NullOptions)
    {
        /// <summary>Gets a value indicating whether the file name is missing or blank.</summary>
        internal bool BlankName => NameChoice < _fileNames.Length - 1;

        /// <summary>Gets a value indicating whether the configuration is read from the file.</summary>
        internal bool UsesFile => !Web && !External;

        /// <summary>Creates a case, turning off the watch flag where the file would be watched, which starts a file watcher.</summary>
        /// <param name="nameChoice">Selects the configuration file name.</param>
        /// <param name="web">Whether the application configuration is used.</param>
        /// <param name="external">Whether log4net is configured externally.</param>
        /// <param name="watch">Whether the file is watched.</param>
        /// <param name="overrides">The number of overrides.</param>
        /// <param name="nullOptions">Whether the options are missing.</param>
        /// <returns>The case.</returns>
        internal static OptionsCase Create(int nameChoice, bool web, bool external, bool watch, int overrides, bool nullOptions)
        {
            var watched = watch && overrides == 0 && !web && !external && nameChoice == _fileNames.Length - 1;
            return new(nameChoice, web, external, watch && !watched, overrides, nullOptions);
        }

        /// <summary>Builds the options for a repository.</summary>
        /// <param name="repositoryName">The repository name.</param>
        /// <returns>The options.</returns>
        internal Log4NetProviderOptions ToOptions(string repositoryName)
        {
            var options = new Log4NetProviderOptions(_fileNames[NameChoice]!, Watch) { LoggerRepository = repositoryName, UseWebOrAppConfig = Web, ExternalConfigurationSetup = External };
            for (var index = 0; index < Overrides; index++)
            {
                options.PropertyOverrides.Add(new() { XPath = "/missing" });
            }

            return options;
        }

        /// <summary>Gets the exception type the constructor must throw.</summary>
        /// <returns>The type, or null when construction succeeds.</returns>
        internal Type? ExpectedException()
        {
            if (NullOptions)
            {
                return typeof(ArgumentNullException);
            }

            if (UsesFile && BlankName)
            {
                return typeof(ArgumentException);
            }

            return Watch && Overrides > 0 ? typeof(NotSupportedException) : null;
        }
    }
}
