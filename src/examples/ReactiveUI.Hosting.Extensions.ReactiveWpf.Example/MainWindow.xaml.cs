// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI;
using ReactiveUI.Hosting.Extensions.Wpf;

namespace ReactiveUI.Hosting.Extensions.Reactive.Example;

/// <summary>
/// MainWindow class derives off ReactiveWindow which implements the IViewFor&lt;TViewModel&gt;
/// interface using a WPF DependencyProperty. We need this to use WhenActivated extension
/// method that helps us handling View and ViewModel activation and deactivation.
/// </summary>
/// <seealso cref="IWpfShell" />
/// <seealso cref="System.Windows.Markup.IComponentConnector" />
[DebuggerDisplay("Title = {Title,nq}")]
public partial class MainWindow : ReactiveWindow<AppViewModel>, IWpfShell
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ViewModel = new();
    }

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        _ = this.WhenActivated(disposableRegistration =>
        {
            _ = this.OneWayBind(
                    ViewModel,
                    static viewModel => viewModel.IsAvailable,
                    static view => view.SearchResultsListBox.Visibility)
                .DisposeWith(disposableRegistration);

            _ = this.OneWayBind(
                    ViewModel,
                    static viewModel => viewModel.SearchResults,
                    static view => view.SearchResultsListBox.ItemsSource)
                .DisposeWith(disposableRegistration);

            _ = this.Bind(
                    ViewModel,
                    static viewModel => viewModel.SearchTerm,
                    static view => view.SearchTextBox.Text)
                .DisposeWith(disposableRegistration);
        });
    }
}
