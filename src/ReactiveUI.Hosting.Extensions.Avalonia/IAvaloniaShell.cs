// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Avalonia.Input;

namespace ReactiveUI.Hosting.Extensions.Avalonia;

/// <summary>Defines a contract for managing the Avalonia application's lifecycle and user interface components.</summary>
/// <remarks>Implementations of this interface should provide functionality to initialize, configure, and control
/// the Avalonia application environment. This includes handling window creation, application startup, and exit
/// procedures. Use this interface to abstract the shell responsibilities and enable flexible integration with
/// Avalonia-based applications.</remarks>
public interface IAvaloniaShell : IInputElement;
