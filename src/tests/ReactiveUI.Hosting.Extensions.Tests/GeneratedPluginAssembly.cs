// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Emit;
using Microsoft.Extensions.DependencyInjection;

namespace ReactiveUI.Hosting.Extensions.Tests;

/// <summary>Builds small assemblies with chosen plugin type shapes.</summary>
internal static class GeneratedPluginAssembly
{
    /// <summary>Stores the name of the plugin method.</summary>
    private const string ConfigureMethodName = "ConfigureHost";

    /// <summary>Stores the name of the nested plugin type.</summary>
    private const string NestedTypeName = "Inner";

    /// <summary>Stores the attributes of the plugin method implementation.</summary>
    private const MethodAttributes ImplementationAttributes =
        MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot;

    /// <summary>Stores the attributes of the abstract plugin method.</summary>
    private const MethodAttributes AbstractAttributes =
        MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Abstract | MethodAttributes.HideBySig | MethodAttributes.NewSlot;

    /// <summary>Stores the parameter types of the plugin configure method.</summary>
    private static readonly Type[] _configureParameters = [typeof(object), typeof(IServiceCollection)];

    /// <summary>Builds an assembly holding the described types.</summary>
    /// <param name="assemblyName">The assembly simple name.</param>
    /// <param name="pluginInterface">The plugin interface the generated plugins implement.</param>
    /// <param name="types">The types to define, in definition order.</param>
    /// <returns>An assembly stand-in that reports the created types.</returns>
    internal static Assembly Create(string assemblyName, Type pluginInterface, GeneratedTypeSpec[] types)
    {
        var builder = AssemblyBuilder.DefineDynamicAssembly(new(assemblyName), AssemblyBuilderAccess.RunAndCollect);
        var module = builder.DefineDynamicModule(assemblyName);
        List<Type> created = new();
        foreach (var spec in types)
        {
            Define(module, pluginInterface, spec, created);
        }

        return new GeneratedAssembly(assemblyName, [.. created]);
    }

    /// <summary>Defines and creates one type, adding it and any nested types to the list.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="pluginInterface">The plugin interface.</param>
    /// <param name="spec">The type description.</param>
    /// <param name="created">Receives the created types.</param>
    private static void Define(ModuleBuilder module, Type pluginInterface, GeneratedTypeSpec spec, List<Type> created)
    {
        switch (spec.Kind)
        {
            case GeneratedPluginKind.Concrete:
            {
                created.Add(DefineClass(module, spec.FullName, TypeAttributes.Public | TypeAttributes.Class, pluginInterface, withMethod: true));
                break;
            }

            case GeneratedPluginKind.InternalConcrete:
            {
                created.Add(DefineClass(module, spec.FullName, TypeAttributes.NotPublic | TypeAttributes.Class, pluginInterface, withMethod: true));
                break;
            }

            case GeneratedPluginKind.NonPlugin:
            {
                created.Add(DefineClass(module, spec.FullName, TypeAttributes.Public | TypeAttributes.Class, null, withMethod: false));
                break;
            }

            case GeneratedPluginKind.Abstract:
            {
                created.Add(DefineAbstract(module, spec.FullName, pluginInterface));
                break;
            }

            case GeneratedPluginKind.InterfaceDerived:
            {
                var builder = module.DefineType(spec.FullName, TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract, null, [pluginInterface]);
                created.Add(builder.CreateType());
                break;
            }

            case GeneratedPluginKind.StructPlugin:
            {
                var builder = module.DefineType(spec.FullName, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.SequentialLayout, typeof(ValueType), [pluginInterface]);
                DefineConfigureMethod(builder);
                created.Add(builder.CreateType());
                break;
            }

            case GeneratedPluginKind.NoDefaultConstructor:
            {
                created.Add(DefineWithoutDefaultConstructor(module, spec.FullName, pluginInterface));
                break;
            }

            case GeneratedPluginKind.OpenGeneric:
            {
                created.Add(DefineOpenGeneric(module, spec.FullName, pluginInterface));
                break;
            }

            default:
            {
                DefineNested(module, spec.FullName, pluginInterface, created);
                break;
            }
        }
    }

    /// <summary>Defines a class with a default constructor and, optionally, the plugin method.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="fullName">The type full name.</param>
    /// <param name="attributes">The type attributes.</param>
    /// <param name="pluginInterface">The interface to implement, or null for none.</param>
    /// <param name="withMethod">True to define the plugin method.</param>
    /// <returns>The created type.</returns>
    private static Type DefineClass(ModuleBuilder module, string fullName, TypeAttributes attributes, Type? pluginInterface, bool withMethod)
    {
        var builder = module.DefineType(fullName, attributes, typeof(object), pluginInterface is null ? Type.EmptyTypes : [pluginInterface]);
        _ = builder.DefineDefaultConstructor(MethodAttributes.Public);
        if (withMethod)
        {
            DefineConfigureMethod(builder);
        }

        return builder.CreateType();
    }

    /// <summary>Defines an abstract class that leaves the plugin method abstract.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="fullName">The type full name.</param>
    /// <param name="pluginInterface">The plugin interface.</param>
    /// <returns>The created type.</returns>
    private static Type DefineAbstract(ModuleBuilder module, string fullName, Type pluginInterface)
    {
        var builder = module.DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Abstract, typeof(object), [pluginInterface]);
        _ = builder.DefineDefaultConstructor(MethodAttributes.Public);
        _ = builder.DefineMethod(ConfigureMethodName, AbstractAttributes, typeof(void), _configureParameters);
        return builder.CreateType();
    }

    /// <summary>Defines a plugin class whose only constructor takes an argument.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="fullName">The type full name.</param>
    /// <param name="pluginInterface">The plugin interface.</param>
    /// <returns>The created type.</returns>
    private static Type DefineWithoutDefaultConstructor(ModuleBuilder module, string fullName, Type pluginInterface)
    {
        var builder = module.DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class, typeof(object), [pluginInterface]);
        var constructor = builder.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, [typeof(int)]);
        var il = constructor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
        il.Emit(OpCodes.Ret);
        DefineConfigureMethod(builder);
        return builder.CreateType();
    }

    /// <summary>Defines a public open generic plugin class, named with a generic arity suffix.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="fullName">The type full name without the arity suffix.</param>
    /// <param name="pluginInterface">The plugin interface.</param>
    /// <returns>The created type.</returns>
    private static Type DefineOpenGeneric(ModuleBuilder module, string fullName, Type pluginInterface)
    {
        var builder = module.DefineType($"{fullName}`1", TypeAttributes.Public | TypeAttributes.Class, typeof(object), [pluginInterface]);
        _ = builder.DefineGenericParameters("T");
        _ = builder.DefineDefaultConstructor(MethodAttributes.Public);
        DefineConfigureMethod(builder);
        return builder.CreateType();
    }

    /// <summary>Defines a container class with a public nested plugin class.</summary>
    /// <param name="module">The module that owns the type.</param>
    /// <param name="fullName">The container full name.</param>
    /// <param name="pluginInterface">The plugin interface.</param>
    /// <param name="created">Receives the container and the nested type.</param>
    private static void DefineNested(ModuleBuilder module, string fullName, Type pluginInterface, List<Type> created)
    {
        var container = module.DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class);
        _ = container.DefineDefaultConstructor(MethodAttributes.Public);
        var nested = container.DefineNestedType(NestedTypeName, TypeAttributes.NestedPublic | TypeAttributes.Class, typeof(object), [pluginInterface]);
        _ = nested.DefineDefaultConstructor(MethodAttributes.Public);
        DefineConfigureMethod(nested);
        created.Add(container.CreateType());
        created.Add(nested.CreateType());
    }

    /// <summary>Defines an empty implementation of the plugin method.</summary>
    /// <param name="builder">The type builder.</param>
    private static void DefineConfigureMethod(TypeBuilder builder)
    {
        var method = builder.DefineMethod(ConfigureMethodName, ImplementationAttributes, typeof(void), _configureParameters);
        method.GetILGenerator().Emit(OpCodes.Ret);
    }
}
