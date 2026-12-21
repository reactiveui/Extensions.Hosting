// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Hosting.Extensions.ReactiveAvalonia.Example;

namespace ReactiveUI.Hosting.Extensions.Avalonia.Tests;

/// <summary>Verifies the Reactive Avalonia example's Primitives-based view model.</summary>
public sealed class ReactiveAvaloniaExampleTests
{
    /// <summary>Verifies property helpers initialize and an empty search term raises a change notification.</summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Test]
    public async Task EmptySearchTerm_InitializesBindingsAndNotifies()
    {
        var viewModel = new AppViewModel();
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        viewModel.SearchTerm = string.Empty;

        await Assert.That(viewModel.SearchTerm).IsEqualTo(string.Empty);
        await Assert.That(changedProperties).Contains(nameof(AppViewModel.SearchTerm));
        await Assert.That(viewModel.IsAvailable).IsFalse();
    }
}
