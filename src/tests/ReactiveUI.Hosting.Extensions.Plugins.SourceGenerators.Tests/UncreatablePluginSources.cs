// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>Marked classes that generated code cannot create, one per reason, as the generator and RXHP001 see them.</summary>
internal static class UncreatablePluginSources
{
    /// <summary>The <c>ConfigureHost</c> member every plug-in class declares.</summary>
    internal const string ConfigureHost = "public void ConfigureHost(object hostBuilderContext, IServiceCollection serviceCollection) { }";

    /// <summary>The reason for an abstract or static class.</summary>
    private const string AbstractReason = "is abstract or static";

    /// <summary>The reason for a generic class.</summary>
    private const string GenericReason = "is generic or nested in a generic type";

    /// <summary>The reason for a class that generated code cannot see.</summary>
    private const string NotAccessibleReason = "is private, protected or file-local, or is nested in such a type";

    /// <summary>The reason for a class without a usable parameterless constructor.</summary>
    private const string NoConstructorReason = "has no public or internal parameterless constructor";

    /// <summary>The reason for an order that is not an int or an enum value that fits in one.</summary>
    private const string InvalidOrderReason = "has a PluginOrder value that is not an int or an enum value that fits in an int";

    /// <summary>Gets every case: the class name RXHP001 names, the declarations, and the reason it gives.</summary>
    internal static IReadOnlyList<UncreatablePlugin> Cases { get; } =
    [
        new(
            "AbstractPlugin",
            $"[RegisterPlugin] public abstract class AbstractPlugin : IPlugin {{ {ConfigureHost} }}",
            AbstractReason),
        new(
            "StaticPlugin",
            "[RegisterPlugin] public static class StaticPlugin { }",
            AbstractReason),
        new(
            "GenericPlugin",
            $"[RegisterPlugin] public sealed class GenericPlugin<T> : IPlugin {{ {ConfigureHost} }}",
            GenericReason),
        new(
            "InnerPlugin",
            $"public static class GenericOuter<T> {{ [RegisterPlugin] public sealed class InnerPlugin : IPlugin {{ {ConfigureHost} }} }}",
            GenericReason),
        new(
            "NotAPlugin",
            "[RegisterPlugin] public sealed class NotAPlugin { }",
            "does not implement IPlugin"),
        new(
            "PrivatePlugin",
            $"public static class PrivateHolder {{ [RegisterPlugin] private sealed class PrivatePlugin : IPlugin {{ {ConfigureHost} }} }}",
            NotAccessibleReason),
        new(
            "ProtectedPlugin",
            $"public class ProtectedHolder {{ [RegisterPlugin] protected sealed class ProtectedPlugin : IPlugin {{ {ConfigureHost} }} }}",
            NotAccessibleReason),
        new(
            "PrivateProtectedPlugin",
            $"public class PrivateProtectedHolder {{ [RegisterPlugin] private protected sealed class PrivateProtectedPlugin : IPlugin {{ {ConfigureHost} }} }}",
            NotAccessibleReason),
        new(
            "DeepPlugin",
            $"public static class DeepHolder {{ private static class Hidden {{ [RegisterPlugin] public sealed class DeepPlugin : IPlugin {{ {ConfigureHost} }} }} }}",
            NotAccessibleReason),
        new(
            "FileLocalPlugin",
            $"[RegisterPlugin] file sealed class FileLocalPlugin : IPlugin {{ {ConfigureHost} }}",
            NotAccessibleReason),
        new(
            "NeedsArgumentPlugin",
            $"[RegisterPlugin] public sealed class NeedsArgumentPlugin : IPlugin {{ public NeedsArgumentPlugin(int value) {{ }} {ConfigureHost} }}",
            NoConstructorReason),
        new(
            "PrivateConstructorPlugin",
            $"[RegisterPlugin] public sealed class PrivateConstructorPlugin : IPlugin {{ private PrivateConstructorPlugin() {{ }} {ConfigureHost} }}",
            NoConstructorReason),
        new(
            "ProtectedConstructorPlugin",
            $"[RegisterPlugin] public class ProtectedConstructorPlugin : IPlugin {{ protected ProtectedConstructorPlugin() {{ }} {ConfigureHost} }}",
            NoConstructorReason),
        new(
            "TextOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(\"late\")] public sealed class TextOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "FractionOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(3.5)] public sealed class FractionOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "BooleanOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(true)] public sealed class BooleanOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "CharacterOrderPlugin",
            $"[RegisterPlugin] [PluginOrder((object)'a')] public sealed class CharacterOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "NullOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(null)] public sealed class NullOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "TypeOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(typeof(int))] public sealed class TypeOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "LongOrderPlugin",
            $"[RegisterPlugin] [PluginOrder(long.MaxValue)] public sealed class LongOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
        new(
            "HugeEnumOrderPlugin",
            $"public enum Huge : ulong {{ Value = ulong.MaxValue }} [RegisterPlugin] [PluginOrder(Huge.Value)] public sealed class HugeEnumOrderPlugin : IPlugin {{ {ConfigureHost} }}",
            InvalidOrderReason),
    ];

    /// <summary>Gets every case in one source file.</summary>
    internal static string All { get; } = CreateAll();

    /// <summary>Finds the case for a class name.</summary>
    /// <param name="name">The class name.</param>
    /// <returns>The case.</returns>
    /// <exception cref="ArgumentOutOfRangeException">No case has that name.</exception>
    internal static UncreatablePlugin Find(string name)
    {
        foreach (var plugin in Cases)
        {
            if (plugin.Name == name)
            {
                return plugin;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(name), name, "No uncreatable plug-in case has that name.");
    }

    /// <summary>Wraps declarations in a source file that uses a plug-in package.</summary>
    /// <param name="declarations">The declarations.</param>
    /// <param name="packageNamespace">The package namespace.</param>
    /// <returns>The source.</returns>
    internal static string Wrap(string declarations, string packageNamespace = "ReactiveUI.Hosting.Extensions.Plugins") =>
        $$"""
        using Microsoft.Extensions.DependencyInjection;
        using {{packageNamespace}};

        namespace Sample
        {
            {{declarations}}
        }
        """;

    /// <summary>Joins every case into one source file.</summary>
    /// <returns>The source.</returns>
    private static string CreateAll()
    {
        var declarations = new StringBuilder();
        foreach (var plugin in Cases)
        {
            _ = declarations.AppendLine(plugin.Declarations);
        }

        return Wrap(declarations.ToString());
    }
}
