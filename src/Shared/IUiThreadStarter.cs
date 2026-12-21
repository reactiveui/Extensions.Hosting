// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Starts a platform UI thread.</summary>
internal interface IUiThreadStarter
{
    /// <summary>Starts the UI thread.</summary>
    void Start();
}
