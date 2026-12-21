// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators;

/// <summary>Creates the plug-ins marked with <c>[RegisterPlugin]</c> without runtime reflection.</summary>
/// <remarks>
/// An assembly that marks plug-ins gets a public <c>GeneratedPluginProvider</c> class, in a namespace named after the
/// assembly, that implements the package's <c>IPluginProvider</c>. Plug-in scanning finds it among the exported types it
/// already reads and creates the plug-ins through it. Every compilation that references a plug-in package also gets an
/// internal <c>ConfigureGeneratedPlugins</c> extension method, in the same namespace, that creates its own plug-ins and
/// those of the plug-in assemblies it references, with no scanning at all. The generator adds no attribute types: everything
/// it writes uses the public API of the plug-in package. The rules for which classes can be created are shared with the
/// analyzers, which report the classes this generator skips.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class PluginProviderGenerator : IIncrementalGenerator
{
    /// <summary>The attribute that excludes generated types from code coverage.</summary>
    private const string ExcludeFromCodeCoverageAttribute = "[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]";

    /// <summary>The documentation comment that inherits a base member's documentation.</summary>
    private const string InheritDocComment = "/// <inheritdoc/>";

    /// <summary>The expected length of a provider source before its plug-ins.</summary>
    private const int ProviderSourceCapacity = 1024;

    /// <summary>The expected length each plug-in adds to a provider source.</summary>
    private const int CapacityPerPlugin = 128;

    /// <summary>The expected length of the host extensions source before its providers.</summary>
    private const int HostExtensionsSourceCapacity = 2048;

    /// <summary>The expected length each provider adds to the host extensions source.</summary>
    private const int CapacityPerProvider = 256;

    /// <summary>The fully qualified generator name written to generated-code attributes.</summary>
    private static readonly string GeneratorName = typeof(PluginProviderGenerator).FullName!;

    /// <summary>The generator assembly version written to generated-code attributes.</summary>
    private static readonly string GeneratorVersion = typeof(PluginProviderGenerator).Assembly.GetName().Version!.ToString();

    /// <summary>The <c>GeneratedCode</c> attribute stamped on the generated types.</summary>
    private static readonly string GeneratedCodeAttribute =
        $"[global::System.CodeDom.Compiler.GeneratedCode(\"{GeneratorName}\", \"{GeneratorVersion}\")]";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var corePlugins = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                PluginLibrary.Core.RegisterPluginAttribute,
                static (node, _) => node is TypeDeclarationSyntax,
                static (ctx, token) => PluginType.Create(in ctx, PluginLibrary.Core, token))
            .Collect()
            .Select(static (plugins, _) => PluginType.Sort(plugins))
            .WithTrackingName(TrackingNames.CorePlugins);

        var reactivePlugins = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                PluginLibrary.Reactive.RegisterPluginAttribute,
                static (node, _) => node is TypeDeclarationSyntax,
                static (ctx, token) => PluginType.Create(in ctx, PluginLibrary.Reactive, token))
            .Collect()
            .Select(static (plugins, _) => PluginType.Sort(plugins))
            .WithTrackingName(TrackingNames.ReactivePlugins);

        // Every compilation that references a plug-in package gets ConfigureGeneratedPlugins, even with no plug-ins of its
        // own, so the targets are always read. They hold only strings, so they compare equal across edits.
        var targets = context.CompilationProvider
            .Select(CompilationTargets.Create)
            .WithTrackingName(TrackingNames.PluginTargets);

        context.RegisterSourceOutput(
            corePlugins.Combine(targets.Select(static (target, _) => target.Core)),
            static (spc, input) => AddSources(in spc, input.Left, input.Right));
        context.RegisterSourceOutput(
            reactivePlugins.Combine(targets.Select(static (target, _) => target.Reactive)),
            static (spc, input) => AddSources(in spc, input.Left, input.Right));
    }

    /// <summary>Adds the provider and host extension sources for one plug-in package.</summary>
    /// <param name="context">The source production context.</param>
    /// <param name="plugins">The compilation's own plug-ins.</param>
    /// <param name="target">The compilation's target, or null when it does not reference the package.</param>
    internal static void AddSources(in SourceProductionContext context, EquatableArray<PluginType> plugins, PluginTarget? target)
    {
        if (target is null)
        {
            return;
        }

        var hasOwnProvider = !plugins.IsEmpty;
        if (hasOwnProvider)
        {
            context.AddSource($"{target.Library.Namespace}.GeneratedPluginProvider.g.cs", GenerateProviderSource(plugins, target));
        }

        context.AddSource($"{target.Library.Namespace}.GeneratedPluginHostExtensions.g.cs", GenerateHostExtensionsSource(target, hasOwnProvider));
    }

    /// <summary>Generates the provider that creates this assembly's plug-ins.</summary>
    /// <param name="plugins">The sorted plug-ins, at least one.</param>
    /// <param name="target">The compilation's target.</param>
    /// <returns>The generated C# source.</returns>
    /// <remarks>
    /// The class is public so plug-in scanning finds it among the exported types and a host that references the assembly
    /// can create it without reflection. It sits in a namespace named after the assembly so no two assemblies declare the
    /// same type. The source avoids <c>#nullable</c> and newer syntax because .NET Framework projects default to C# 7.3.
    /// </remarks>
    internal static string GenerateProviderSource(EquatableArray<PluginType> plugins, PluginTarget target)
    {
        var library = target.Library.Namespace;
        var writer = new SourceWriter(ProviderSourceCapacity + (plugins.Length * CapacityPerPlugin));
        _ = writer.Line("// <auto-generated/>")
            .Line("#pragma warning disable")
            .BlankLine()
            .Append("namespace ").Line(target.ProviderNamespace)
            .OpenBlock()
            .Summary("Creates the plug-ins marked with [RegisterPlugin] in this assembly without reflection.")
            .Line(GeneratedCodeAttribute)
            .Line(ExcludeFromCodeCoverageAttribute)
            .Line("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]")
            .Append("public sealed class ").Append(GeneratedNames.ProviderClassName).Append(" : global::").Append(library).Line(".IPluginProvider")
            .OpenBlock()
            .Line(InheritDocComment)
            .Append("public int Count => ").Append(plugins.Length).Line(";")
            .BlankLine()
            .Line(InheritDocComment)
            .Append("public global::").Append(library).Line(".IPlugin CreatePlugin(int index)")
            .OpenBlock()
            .Line("switch (index)")
            .OpenBlock();

        var values = plugins.Values;
        for (var index = 0; index < values.Length; index++)
        {
            _ = writer.Append("case ").Append(index).Line(":")
                .Append("    return new ").Append(values[index].TypeName).Line("();");
        }

        _ = writer.Line("default:")
            .Line("    throw new global::System.ArgumentOutOfRangeException(nameof(index));")
            .CloseBlock()
            .CloseBlock()
            .BlankLine()
            .Line(InheritDocComment)
            .Line("public int GetOrder(int index)")
            .OpenBlock()
            .Line("switch (index)")
            .OpenBlock();

        for (var index = 0; index < values.Length; index++)
        {
            _ = writer.Append("case ").Append(index).Line(":")
                .Append("    return ").Append(values[index].Order).Line(";");
        }

        _ = writer.Line("default:")
            .Line("    throw new global::System.ArgumentOutOfRangeException(nameof(index));")
            .CloseBlock()
            .CloseBlock()
            .CloseBlock()
            .CloseBlock();
        return writer.ToString();
    }

    /// <summary>Generates <c>ConfigureGeneratedPlugins</c>, which configures the plug-ins of this assembly and the plug-in assemblies it references.</summary>
    /// <param name="target">The compilation's target.</param>
    /// <param name="hasOwnProvider">Whether this assembly has a provider of its own, listed first.</param>
    /// <returns>The generated C# source.</returns>
    /// <remarks>
    /// The class is internal and sits in the namespace named after the assembly, beside its provider, so an assembly granted
    /// <c>InternalsVisibleTo</c> by another never sees a second class with the same name.
    /// </remarks>
    internal static string GenerateHostExtensionsSource(PluginTarget target, bool hasOwnProvider)
    {
        var library = target.Library.Namespace;
        var providers = new List<string>(target.ReferencedProviders.Length + 1);
        if (hasOwnProvider)
        {
            providers.Add(target.ProviderTypeName);
        }

        providers.AddRange(target.ReferencedProviders.Values);

        var writer = new SourceWriter(HostExtensionsSourceCapacity + (providers.Count * CapacityPerProvider));
        _ = writer.Line("// <auto-generated/>")
            .Line("#pragma warning disable")
            .BlankLine()
            .Append("namespace ").Line(target.ProviderNamespace)
            .OpenBlock()
            .Summary("Configures the plug-ins the plug-in source generator found when this project was compiled.")
            .Line(GeneratedCodeAttribute)
            .Line(ExcludeFromCodeCoverageAttribute)
            .Append("internal static class ").Line(GeneratedNames.HostExtensionsClassName)
            .OpenBlock();

        AppendConfigureMethod(writer, library, "global::Microsoft.Extensions.Hosting.IHostBuilder", providers);
        _ = writer.BlankLine();
        AppendConfigureMethod(writer, library, "global::Microsoft.Extensions.Hosting.IHostApplicationBuilder", providers);

        _ = writer.CloseBlock()
            .CloseBlock();
        return writer.ToString();
    }

    /// <summary>Writes one <c>ConfigureGeneratedPlugins</c> overload.</summary>
    /// <param name="writer">The writer, inside the class body; left at the same level.</param>
    /// <param name="library">The plug-in package's namespace.</param>
    /// <param name="builderType">The <c>global::</c>-qualified builder type the overload extends.</param>
    /// <param name="providers">The <c>global::</c>-qualified provider types, in configuration order for equal plug-in orders.</param>
    private static void AppendConfigureMethod(SourceWriter writer, string library, string builderType, List<string> providers)
    {
        _ = writer.Summary("Configures the host with the plug-ins marked with [RegisterPlugin] in this project and in the plug-in assemblies it references, without scanning or reflection.")
            .Line("/// <param name=\"hostBuilder\">The host builder.</param>")
            .Line("/// <returns>The same host builder.</returns>")
            .Append("public static ").Append(builderType).Append(" ConfigureGeneratedPlugins(this ").Append(builderType).Line(" hostBuilder)")
            .OpenBlock()
            .Append("return global::").Append(library).Append(".HostBuilderPluginExtensions.ConfigurePluginProviders(hostBuilder");

        foreach (var provider in providers)
        {
            _ = writer.Append(", new ").Append(provider).Append("()");
        }

        _ = writer.Line(");")
            .CloseBlock();
    }
}
