// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Hosting.Extensions.WinForms;
#if REACTIVE_SHIM
using ControlSequencer = ReactiveUI.Primitives.Reactive.Concurrency.ControlSequencer;
using RxSchedulers = ReactiveUI.Reactive.RxSchedulers;
#else
using ControlSequencer = ReactiveUI.Primitives.Concurrency.ControlSequencer;
using RxSchedulers = ReactiveUI.RxSchedulers;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.WinForms;
#else
namespace ReactiveUI.Hosting.Extensions.WinForms;
#endif

/// <summary>Initializes ReactiveUI on the hosted Windows Forms UI thread.</summary>
internal sealed class ReactiveUiWinFormsService : IWinFormsService
{
    /// <inheritdoc />
    public void Initialize() => RxSchedulers.MainThreadScheduler = ControlSequencer.Main;
}
