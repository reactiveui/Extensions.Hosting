// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using LoadedAssembly = System.Reflection.Assembly;
using ReactiveIPlugin = ReactiveUI.Hosting.Extensions.Reactive.Plugins.IPlugin;
using ReflectionAssemblyName = System.Reflection.AssemblyName;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Builds in-memory compilations against a chosen set of plug-in packages, and runs the generator over them.</summary>
internal static class TestCompilation
{
    /// <summary>The assembly name the scenarios compile as, unless they choose another.</summary>
    internal const string SampleAssemblyName = "Sample.Plugins";

    /// <summary>The language version of C# 7.3, the default for .NET Framework projects, which generated code must compile with.</summary>
    internal static readonly CSharpParseOptions OldestParseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp7_3);

    /// <summary>The newest language version, for scenarios that use newer syntax such as file-local types.</summary>
    internal static readonly CSharpParseOptions LatestParseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);

    /// <summary>The folder that holds the framework assemblies.</summary>
    private static readonly string FrameworkFolder = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

    /// <summary>Gets the framework references alone, with no plug-in package.</summary>
    internal static ImmutableArray<MetadataReference> FrameworkReferences { get; } = CreateFrameworkReferences();

    /// <summary>Gets the framework and the <c>ReactiveUI.Hosting.Extensions.Plugins</c> package with its dependencies.</summary>
    internal static ImmutableArray<MetadataReference> CoreReferences { get; } = WithPackages([typeof(IPlugin).Assembly]);

    /// <summary>Gets the framework and the <c>ReactiveUI.Hosting.Extensions.Plugins.Reactive</c> package with its dependencies.</summary>
    internal static ImmutableArray<MetadataReference> ReactiveReferences { get; } = WithPackages([typeof(ReactiveIPlugin).Assembly]);

    /// <summary>Gets the framework and both plug-in packages.</summary>
    internal static ImmutableArray<MetadataReference> BothReferences { get; } = WithPackages([typeof(IPlugin).Assembly, typeof(ReactiveIPlugin).Assembly]);

    /// <summary>Creates a library compilation.</summary>
    /// <param name="source">The source.</param>
    /// <param name="references">The references.</param>
    /// <param name="assemblyName">The assembly name, which may be null for an unnamed compilation.</param>
    /// <param name="parseOptions">The parse options, or null for C# 7.3.</param>
    /// <returns>The compilation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CSharpCompilation Create(string source, ImmutableArray<MetadataReference> references, string? assemblyName = SampleAssemblyName, CSharpParseOptions? parseOptions = null) =>
        CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, parseOptions ?? OldestParseOptions, path: "Sample.cs")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));

    /// <summary>Runs the generator over a compilation, tracking every step.</summary>
    /// <param name="compilation">The compilation, whose first tree's parse options the generated sources use.</param>
    /// <returns>The driver and the compilation with the generated sources added.</returns>
    internal static GeneratorRun Run(CSharpCompilation compilation)
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new PluginProviderGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options,
            driverOptions: new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return new(driver, output);
    }

    /// <summary>Gets a compilation's errors and warnings as text.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>One line per error or warning; empty when it compiles clean.</returns>
    internal static List<string> GetProblems(Compilation compilation)
    {
        var problems = new List<string>();
        foreach (var diagnostic in compilation.GetDiagnostics())
        {
            if (diagnostic.Severity >= DiagnosticSeverity.Warning)
            {
                problems.Add(diagnostic.ToString());
            }
        }

        return problems;
    }

    /// <summary>Gets the hint names of the sources a run generated.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The hint names, in output order.</returns>
    internal static List<string> GetHintNames(GeneratorRun run)
    {
        var names = new List<string>();
        foreach (var source in run.Driver.GetRunResult().Results[0].GeneratedSources)
        {
            names.Add(source.HintName);
        }

        return names;
    }

    /// <summary>Gets the text of the generated source with a hint name.</summary>
    /// <param name="run">The run.</param>
    /// <param name="hintName">The hint name.</param>
    /// <returns>The source text, or an empty string when no source has that name.</returns>
    internal static string GetSource(GeneratorRun run, string hintName)
    {
        foreach (var source in run.Driver.GetRunResult().Results[0].GeneratedSources)
        {
            if (source.HintName == hintName)
            {
                return source.SourceText.ToString();
            }
        }

        return string.Empty;
    }

    /// <summary>Gets the framework reference assemblies, from the folder that holds the core library.</summary>
    /// <returns>The references.</returns>
    private static ImmutableArray<MetadataReference> CreateFrameworkReferences()
    {
        var references = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (var path in Directory.EnumerateFiles(FrameworkFolder, "*.dll"))
        {
            // The folder also holds native libraries, which are not managed assemblies.
            if (IsManagedAssembly(path))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return references.ToImmutable();
    }

    /// <summary>Adds packages and every non-framework assembly they reference to the framework references.</summary>
    /// <param name="packages">The package assemblies.</param>
    /// <returns>The references.</returns>
    private static ImmutableArray<MetadataReference> WithPackages(LoadedAssembly[] packages)
    {
        var references = ImmutableArray.CreateBuilder<MetadataReference>();
        references.AddRange(FrameworkReferences);
        var added = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<LoadedAssembly>(packages);
        while (pending.TryDequeue(out var assembly))
        {
            if (assembly.Location.StartsWith(FrameworkFolder, StringComparison.Ordinal) || !added.Add(assembly.Location))
            {
                continue;
            }

            references.Add(MetadataReference.CreateFromFile(assembly.Location));
            foreach (var name in assembly.GetReferencedAssemblies())
            {
                pending.Enqueue(LoadedAssembly.Load(name));
            }
        }

        return references.ToImmutable();
    }

    /// <summary>Determines whether a file is a managed assembly.</summary>
    /// <param name="path">The file.</param>
    /// <returns>true for a managed assembly.</returns>
    private static bool IsManagedAssembly(string path)
    {
        try
        {
            _ = ReflectionAssemblyName.GetAssemblyName(path);
            return true;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
    }
}
