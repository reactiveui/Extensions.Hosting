// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using ReactiveUI.Hosting.Extensions.Wpf;
#if REACTIVE_SHIM
using DispatcherSequencer = ReactiveUI.Primitives.Reactive.Concurrency.DispatcherSequencer;
using RxSchedulers = ReactiveUI.Reactive.RxSchedulers;
#else
using DispatcherSequencer = ReactiveUI.Primitives.Concurrency.DispatcherSequencer;
using RxSchedulers = ReactiveUI.RxSchedulers;
#endif

#if REACTIVE_SHIM
namespace ReactiveUI.Hosting.Extensions.Reactive.Wpf;
#else
namespace ReactiveUI.Hosting.Extensions.Wpf;
#endif

/// <summary>Binds ReactiveUI scheduling to the dispatcher owned by the hosted WPF application.</summary>
internal sealed class ReactiveUiWpfSchedulerService : IWpfService
{
    /// <inheritdoc />
    public void Initialize(Application application)
    {
        ArgumentExceptionHelper.ThrowIfNull(application);

        RxSchedulers.MainThreadScheduler = new DispatcherSequencer(application.Dispatcher);
    }
}
