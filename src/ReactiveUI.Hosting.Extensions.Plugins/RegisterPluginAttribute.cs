// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Plugins;
#else
namespace ReactiveUI.Hosting.Extensions.Plugins;
#endif

/// <summary>Marks a plug-in class for the plug-in source generator.</summary>
/// <remarks>The generator adds the class to a <see cref="IPluginProvider"/> for its assembly, so plug-in scanning creates it
/// without searching the assembly's types or using reflection. The class must implement <see cref="IPlugin"/>, must not be abstract
/// or generic, and needs a public or internal parameterless constructor. Once an assembly marks one plug-in, scanning finds only its
/// marked plug-ins, so mark every plug-in of that assembly.</remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RegisterPluginAttribute : Attribute;
