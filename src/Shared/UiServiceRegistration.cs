// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.Shared;

/// <summary>Registers the application and views a UI framework's builder collected.</summary>
internal static class UiServiceRegistration
{
    /// <summary>Registers the configured application under its own type and under the framework's base application type.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="applicationType">The configured application type, or <see langword="null"/> when none was configured.</param>
    /// <param name="application">An existing application instance to register, if any.</param>
    /// <param name="applicationFactory">A factory that creates the application, used when no instance is given.</param>
    /// <param name="baseApplicationType">The framework's base application type.</param>
    /// <param name="invalidTypeMessage">The error message when the configured type does not derive from the base type.</param>
    /// <param name="parameterName">The caller's parameter name, reported in the exception.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="applicationType"/> does not derive from <paramref name="baseApplicationType"/>.</exception>
    internal static void AddApplication(
        IServiceCollection services,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type? applicationType,
        object? application,
        Func<IServiceProvider, object>? applicationFactory,
        Type baseApplicationType,
        string invalidTypeMessage,
        string parameterName)
    {
        if (applicationType is null)
        {
            return;
        }

        UiTypeRequirement.Require(applicationType, baseApplicationType, invalidTypeMessage, parameterName);

        if (application is not null)
        {
            _ = services.AddSingleton(applicationType, application);
        }
        else if (applicationFactory is not null)
        {
            _ = services.AddSingleton(applicationType, applicationFactory);
        }
        else
        {
            _ = services.AddSingleton(applicationType);
        }

        if (applicationType == baseApplicationType)
        {
            return;
        }

        _ = services.AddSingleton(baseApplicationType, serviceProvider => serviceProvider.GetRequiredService(applicationType));
    }

    /// <summary>Registers each view, and resolves the shell interface to the views that implement it.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="viewTypes">The configured window, page or form types.</param>
    /// <param name="shellType">The framework's shell interface.</param>
    internal static void AddViews(IServiceCollection services, IList<Type> viewTypes, Type shellType)
    {
        for (var index = 0; index < viewTypes.Count; index++)
        {
            AddView(services, viewTypes[index], shellType);
        }
    }

    /// <summary>Registers one view, and resolves the shell interface to it when the view implements the interface.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="viewType">The window, page or form type.</param>
    /// <param name="shellType">The framework's shell interface.</param>
    internal static void AddView(
        IServiceCollection services,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewType,
        Type shellType)
    {
        _ = services.AddSingleton(viewType);
        if (!shellType.IsAssignableFrom(viewType))
        {
            return;
        }

        _ = services.AddSingleton(shellType, serviceProvider => serviceProvider.GetRequiredService(viewType));
    }
}
