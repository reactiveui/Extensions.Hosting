// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators.Tests;

/// <summary>A generator run: the driver, for its results and tracked steps, and the compilation with the generated sources added.</summary>
/// <param name="Driver">The driver after the run.</param>
/// <param name="Output">The compilation with the generated sources.</param>
internal sealed record GeneratorRun(GeneratorDriver Driver, Compilation Output);
