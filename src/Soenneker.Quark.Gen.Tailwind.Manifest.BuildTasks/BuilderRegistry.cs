using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Soenneker.Quark.Gen.Tailwind.Manifest.BuildTasks;

internal static partial class BuilderRegistry
{
    internal const DynamicallyAccessedMemberTypes Members = DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields |
        DynamicallyAccessedMemberTypes.PublicNestedTypes;

    private static readonly Dictionary<Type, Lazy<RuntimeMethodCache>> _methods = new();
    private static readonly Dictionary<(Assembly, string), Type> _names = new();
    internal static readonly Dictionary<string, Type> Roots = new(StringComparer.Ordinal);

    static BuilderRegistry() => RegisterTypes();

    private static partial void RegisterTypes();

    private static void Register([DynamicallyAccessedMembers(Members)] Type type)
    {
        _methods.Add(type, new Lazy<RuntimeMethodCache>(() => new RuntimeMethodCache(type)));
        _names.TryAdd((type.Assembly, type.Name), type);
        if (type.Assembly == typeof(ICssBuilder).Assembly && type.Namespace == "Soenneker.Quark" && !type.IsNested && !type.IsGenericType)
            Roots[type.Name] = type;
    }

    internal static Type? Find(string name, Assembly assembly) => _names.GetValueOrDefault((assembly, name));

    internal static RuntimeMethodCache? Methods(Type type) => _methods.GetValueOrDefault(type)?.Value;
}
