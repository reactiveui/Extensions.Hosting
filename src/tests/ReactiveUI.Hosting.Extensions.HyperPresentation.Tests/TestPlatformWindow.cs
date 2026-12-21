// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Tests;

/// <summary>A platform window with no display: it draws with the CPU back end and records what the host does to it.</summary>
[DebuggerDisplay("Title = {Title}, Disposed = {IsDisposed}")]
public sealed class TestPlatformWindow : IPlatformWindow, IAccessibilityBridge
{
    /// <summary>The window's client width and height in pixels.</summary>
    private const int Side = 64;

    /// <summary>The back end the window draws with.</summary>
    private readonly CpuRenderBackend _backend = new(static (_, _, _) => { });

    /// <summary>Ends a pump's wait when work is posted to the window.</summary>
    private readonly SemaphoreSlim _wakes = new(0);

    /// <summary>The window's own observables, which the tests never raise.</summary>
    private readonly Signal<RxVoid> _voids = new();

    /// <summary>The sizes observable.</summary>
    private readonly Signal<SurfaceSize> _sizes = new();

    /// <summary>The states observable.</summary>
    private readonly Signal<WindowStates> _states = new();

    /// <summary>The keys observable.</summary>
    private readonly Signal<KeyInput> _keys = new();

    /// <summary>The typed characters observable.</summary>
    private readonly Signal<TypedCharacter> _characters = new();

    /// <summary>The pointer observable.</summary>
    private readonly Signal<PointerInput> _pointers = new();

    /// <summary>The scroll observable.</summary>
    private readonly Signal<ScrollInput> _scrolls = new();

    /// <summary>The input method deletion observable.</summary>
    private readonly Signal<SurroundingDeletion> _deletions = new();

    /// <summary>The input method selection observable.</summary>
    private readonly Signal<SurroundingSelection> _selections = new();

    /// <summary>Initializes a new instance of the <see cref="TestPlatformWindow"/> class.</summary>
    public TestPlatformWindow() => _backend.Resize(ClientSize);

    /// <summary>Gets the title the host last set.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether the host showed the window.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Gets a value indicating whether the window was disposed.</summary>
    public bool IsDisposed { get; private set; }

    /// <inheritdoc />
    public SurfaceSize ClientSize { get; } = new(Side, Side);

    /// <inheritdoc />
    public ScreenPoint ScreenOrigin { get; }

    /// <inheritdoc />
    public long NativeHandle { get; }

    /// <inheritdoc />
    public double Scale => 1;

    /// <inheritdoc />
    public PlatformTraits Traits { get; } = new(InputConventions.Gnome, RenderBackendKind.Cpu);

    /// <inheritdoc />
    public IRenderBackend Backend => _backend;

    /// <inheritdoc />
    public IAccessibilityBridge Accessibility => this;

    /// <inheritdoc />
    public bool IsAssistiveTechnologyActive => false;

    /// <inheritdoc />
    public IObservable<RxVoid> Exposed => _voids;

    /// <inheritdoc />
    public IObservable<SurfaceSize> Resized => _sizes;

    /// <inheritdoc />
    public IObservable<RxVoid> CloseRequested => _voids;

    /// <inheritdoc />
    public IObservable<WindowStates> StateChanged => _states;

    /// <inheritdoc />
    public IObservable<SurfaceSize> Reconnected => _sizes;

    /// <inheritdoc />
    public IObservable<RxVoid> DisplaysChanged => _voids;

    /// <inheritdoc />
    public IObservable<KeyInput> KeyDown => _keys;

    /// <inheritdoc />
    public IObservable<KeyInput> KeyUp => _keys;

    /// <inheritdoc />
    public IObservable<TypedCharacter> TextInput => _characters;

    /// <inheritdoc />
    public IObservable<PointerInput> PointerDown => _pointers;

    /// <inheritdoc />
    public IObservable<PointerInput> PointerUp => _pointers;

    /// <inheritdoc />
    public IObservable<PointerInput> PointerMoved => _pointers;

    /// <inheritdoc />
    public IObservable<PointerInput> PointerCancelled => _pointers;

    /// <inheritdoc />
    public IObservable<RxVoid> PointerLeft => _voids;

    /// <inheritdoc />
    public IObservable<ScrollInput> Scrolled => _scrolls;

    /// <inheritdoc />
    public IObservable<SurroundingDeletion> SurroundingDeleted => _deletions;

    /// <inheritdoc />
    public IObservable<SurroundingSelection> SurroundingSelected => _selections;

    /// <inheritdoc />
    public void Attach(IAccessibleTree tree)
    {
    }

    /// <inheritdoc />
    public void SetTitle(string title) => Title = title;

    /// <inheritdoc />
    public void SetFullScreen(bool on)
    {
    }

    /// <inheritdoc />
    public void SetCursor(PointerCursor cursor)
    {
    }

    /// <inheritdoc />
    public void SetClipboardText(string text)
    {
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => null;

    /// <inheritdoc />
    public void RequestFrame()
    {
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Wake() => _wakes.Release();

    /// <inheritdoc />
    public void PumpEvents(int timeoutMilliseconds) => _ = _wakes.Wait(timeoutMilliseconds);

    /// <inheritdoc />
    public void Show() => IsShown = true;

    /// <inheritdoc />
    public void Close()
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        _backend.Dispose();
        _wakes.Dispose();
        _voids.Dispose();
        _sizes.Dispose();
        _states.Dispose();
        _keys.Dispose();
        _characters.Dispose();
        _pointers.Dispose();
        _scrolls.Dispose();
        _deletions.Dispose();
        _selections.Dispose();
    }
}
