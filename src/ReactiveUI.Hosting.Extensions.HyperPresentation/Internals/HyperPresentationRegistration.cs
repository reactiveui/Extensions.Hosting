// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.HyperPresentation.Internals;

/// <summary>Adds the HyperPresentation window services to a host, for both kinds of host builder.</summary>
internal static class HyperPresentationRegistration
{
    /// <summary>The host property that holds the context, so the lifetime call finds what the configure call made.</summary>
    private static readonly Type ContextKey = typeof(HyperPresentationContext);

    /// <summary>Registers the window services.</summary>
    /// <param name="properties">The host builder's properties.</param>
    /// <param name="services">The host's services.</param>
    /// <param name="setup">How the window opens.</param>
    /// <exception cref="InvalidOperationException">HyperPresentation is already configured for this host.</exception>
    internal static void Configure(IDictionary<object, object> properties, IServiceCollection services, HyperPresentationWindowSetup setup)
    {
        if (properties.ContainsKey(ContextKey))
        {
            throw new InvalidOperationException("HyperPresentation is already configured for this host.");
        }

        var context = new HyperPresentationContext();
        properties[ContextKey] = context;
        _ = services.AddSingleton(context);
        _ = services.AddSingleton<IHyperPresentationContext>(context);
        _ = services.AddSingleton(setup);
        _ = services.AddSingleton<HyperPresentationThread>();
        _ = services.AddHostedService<HyperPresentationHostedService>();
    }

    /// <summary>Makes closing the window stop the host.</summary>
    /// <param name="properties">The host builder's properties.</param>
    /// <exception cref="NotSupportedException">HyperPresentation is not configured yet.</exception>
    internal static void LinkLifetime(IDictionary<object, object> properties)
    {
        if (!properties.TryGetValue(ContextKey, out var context))
        {
            throw new NotSupportedException("Call ConfigureHyperPresentation before UseHyperPresentationLifetime.");
        }

        ((HyperPresentationContext)context).IsLifetimeLinked = true;
    }
}
