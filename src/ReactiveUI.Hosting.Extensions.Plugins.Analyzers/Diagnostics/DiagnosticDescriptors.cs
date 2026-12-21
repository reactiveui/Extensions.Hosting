// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace ReactiveUI.Hosting.Extensions.Plugins.Analyzers.Diagnostics;

/// <summary>The diagnostics the plug-in analyzers report.</summary>
internal static class DiagnosticDescriptors
{
    /// <summary>The category every plug-in diagnostic shares.</summary>
    internal const string Category = "ReactiveUI.Hosting.Plugins";

    /// <summary>The documentation page for generated plug-in registration.</summary>
    internal const string HelpLink = "https://github.com/reactiveui/Extensions.Hosting/blob/main/docs/plugins/README.md#generated-plug-in-registration";

    /// <summary>A class marked with <c>[RegisterPlugin]</c> cannot be created by generated code.</summary>
    internal static readonly DiagnosticDescriptor UncreatablePluginRule = new(
        id: "RXHP001",
        title: "[RegisterPlugin] class cannot be created by generated code",
        messageFormat: "`{0}` {1}, so the plug-in source generator cannot create it",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Generated code creates a [RegisterPlugin] class with new: it must be a concrete, non-generic IPlugin with an accessible parameterless constructor and an int or enum order.",
        helpLinkUri: HelpLink);

    /// <summary>A plug-in class reflection scanning would find is not marked, in an assembly whose scanning uses the generated provider.</summary>
    internal static readonly DiagnosticDescriptor UnregisteredPluginRule = new(
        id: "RXHP002",
        title: "Plug-in class is not marked with [RegisterPlugin]",
        messageFormat: "`{0}` is not marked with [RegisterPlugin], but this assembly marks other plug-ins, so plug-in scanning will not find it",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Once an assembly marks a plug-in with [RegisterPlugin], scanning creates only the marked plug-ins. Mark every public plug-in class in the assembly.",
        helpLinkUri: HelpLink,
        customTags: WellKnownDiagnosticTags.CompilationEnd);
}
