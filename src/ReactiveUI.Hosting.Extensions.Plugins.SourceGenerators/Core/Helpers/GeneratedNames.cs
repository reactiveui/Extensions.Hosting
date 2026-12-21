// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Helpers;

/// <summary>Names the generated types so that no two assemblies declare the same one.</summary>
internal static class GeneratedNames
{
    /// <summary>The name of each assembly's generated provider, in a namespace named after the assembly.</summary>
    internal const string ProviderClassName = "GeneratedPluginProvider";

    /// <summary>The name of the generated class that holds <c>ConfigureGeneratedPlugins</c>, in the same namespace as the provider.</summary>
    internal const string HostExtensionsClassName = "GeneratedPluginHostExtensions";

    /// <summary>The name used for an assembly that has none.</summary>
    internal const string AnonymousAssemblyName = "Anonymous";

    /// <summary>Names the namespace of an assembly's provider: the plug-in package's <c>Generated</c> namespace followed by the assembly name.</summary>
    /// <param name="library">The plug-in package.</param>
    /// <param name="assemblyName">The assembly name, or null or white space for an unnamed compilation.</param>
    /// <returns>The provider namespace.</returns>
    internal static string ToProviderNamespace(PluginLibrary library, string? assemblyName) =>
        $"{library.Namespace}.Generated.{ToNamespaceSegments(assemblyName)}";

    /// <summary>Renders an assembly name as namespace segments.</summary>
    /// <param name="assemblyName">The assembly name, or null or white space for an unnamed compilation.</param>
    /// <returns>Dot-separated identifier segments.</returns>
    /// <remarks>Dots stay separators, so <c>My.App</c> and <c>My_App</c> get different namespaces.</remarks>
    internal static string ToNamespaceSegments(string? assemblyName)
    {
        var name = string.IsNullOrWhiteSpace(assemblyName) ? AnonymousAssemblyName : assemblyName!;
        var segments = name.Split('.');
        var builder = new StringBuilder(name.Length + segments.Length);
        for (var index = 0; index < segments.Length; index++)
        {
            if (index > 0)
            {
                _ = builder.Append('.');
            }

            AppendSegment(builder, segments[index]);
        }

        return builder.ToString();
    }

    /// <summary>Appends one namespace segment, with every character that cannot appear in an identifier replaced by an underscore.</summary>
    /// <param name="builder">The builder to append to.</param>
    /// <param name="segment">The segment, which may be empty when the name has consecutive dots.</param>
    private static void AppendSegment(StringBuilder builder, string segment)
    {
        // A segment must not be empty, start with a digit or be a keyword, so those get a leading underscore.
        if (segment.Length == 0 || (!char.IsLetter(segment[0]) && segment[0] != '_') || SyntaxFacts.GetKeywordKind(segment) != SyntaxKind.None)
        {
            _ = builder.Append('_');
        }

        foreach (var character in segment)
        {
            _ = builder.Append(char.IsLetterOrDigit(character) || character == '_' ? character : '_');
        }
    }
}
