// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins.Internals;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins.Internals;
#endif

/// <summary>Provides methods for resolving the paths of managed assemblies and unmanaged DLLs relative to a specified plugin directory.</summary>
/// <param name="pluginPath">The absolute path to the root directory containing the plugin and its dependencies. Cannot be null or empty.</param>
[DebuggerDisplay("Plugin directory = {_pluginPath,nq}")]
public sealed class AssemblyDependencyResolver(string pluginPath)
{
#if !NETFRAMEWORK
    /// <summary>The directory separator as a string, so it can be joined without an intermediate string.</summary>
    private static readonly string DirectorySeparator = Path.DirectorySeparatorChar.ToString();

#endif

    /// <summary>Stores the plugin path value.</summary>
    private readonly string _pluginPath = Path.GetDirectoryName(pluginPath) ?? string.Empty;

    /// <summary>Resolves the file system path to the assembly file corresponding to the specified assembly name, if it exists in the plugin directory.</summary>
    /// <param name="assemblyName">The assembly name to resolve to a file path. Cannot be null.</param>
    /// <returns>The full path to the assembly file if it exists in the plugin directory; otherwise, null.</returns>
    /// <exception cref="ArgumentNullException">Thrown if assemblyName is null.</exception>
    public string? ResolveAssemblyToPath(AssemblyName assemblyName)
    {
        ArgumentExceptionHelper.ThrowIfNull(assemblyName);

        // A name-less assembly has no file to look for, so skip building a path and checking the disk.
        var name = assemblyName.Name;
        return string.IsNullOrEmpty(name) ? null : ResolveExistingPath(name!, ".dll");
    }

    /// <summary>Resolves the specified unmanaged DLL name to an absolute file path on disk.</summary>
    /// <param name="unmanagedDllName">The name of the unmanaged DLL to locate. This should not include a path or file extension.</param>
    /// <returns>The absolute path to the located unmanaged DLL, or null if the DLL cannot be found.</returns>
    /// <exception cref="ArgumentException">Thrown if unmanagedDllName is null, empty, or consists only of white-space characters.</exception>
    public string? ResolveUnmanagedDllToPath(string unmanagedDllName)
    {
        var libraryName = !string.IsNullOrWhiteSpace(unmanagedDllName)
            ? unmanagedDllName
            : throw new ArgumentException("The unmanaged DLL name cannot be null, empty, or consist only of white-space characters.", nameof(unmanagedDllName));

        return ResolveExistingPath(libraryName, Path.HasExtension(libraryName) ? string.Empty : ".dll");
    }

    /// <summary>Builds the path of a file inside a directory, with one allocation for the result.</summary>
    /// <param name="directory">The directory that holds the file.</param>
    /// <param name="name">The file name without the extension to add.</param>
    /// <param name="extension">The extension to append, including the dot, or an empty string.</param>
    /// <returns>The combined path. A rooted <paramref name="name"/> replaces the directory, as with <see cref="Path.Combine(string, string)"/>.</returns>
    internal static string CombineFilePath(string directory, string name, string extension)
    {
#if NETFRAMEWORK
        return Path.Combine(directory, name + extension);
#else
        if (directory.Length == 0 || Path.IsPathRooted(name))
        {
            return Path.Combine(directory, string.Concat(name, extension));
        }

        var lastCharacter = directory[^1];
        return lastCharacter == Path.DirectorySeparatorChar || lastCharacter == Path.AltDirectorySeparatorChar
            ? string.Concat(directory.AsSpan(), name.AsSpan(), extension.AsSpan())
            : string.Concat(directory.AsSpan(), DirectorySeparator.AsSpan(), name.AsSpan(), extension.AsSpan());
#endif
    }

    /// <summary>Resolves a file inside the plugin path when it exists.</summary>
    /// <param name="name">The file name without the extension to add.</param>
    /// <param name="extension">The extension to append, including the dot, or an empty string.</param>
    /// <returns>The resolved path, or null when the file does not exist.</returns>
    private string? ResolveExistingPath(string name, string extension)
    {
        var path = CombineFilePath(_pluginPath, name, extension);
        return File.Exists(path) ? path : null;
    }
}
