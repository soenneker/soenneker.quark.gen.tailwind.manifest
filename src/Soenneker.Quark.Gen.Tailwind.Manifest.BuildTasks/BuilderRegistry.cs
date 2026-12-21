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
    private static readonly Dictionary<Assembly, Dictionary<string, Type>> _names = new();
    internal static readonly Dictionary<string, Type> Roots = new(StringComparer.Ordinal);

    static BuilderRegistry() => RegisterTypes();

    private static partial void RegisterTypes();

    private static void Register([DynamicallyAccessedMembers(Members)] Type type)
    {
        _methods.Add(type, new Lazy<RuntimeMethodCache>(() => new RuntimeMethodCache(type)));
        if (!_names.TryGetValue(type.Assembly, out Dictionary<string, Type>? names))
            _names.Add(type.Assembly, names = new(StringComparer.Ordinal));
        names.TryAdd(type.Name, type);
        if (type.Assembly == typeof(ICssBuilder).Assembly && type.Namespace == "Soenneker.Quark" && !type.IsNested && !type.IsGenericType)
            Roots[type.Name] = type;
    }

    internal static Type? Find(ReadOnlySpan<char> name, Assembly assembly) =>
        _names.TryGetValue(assembly, out Dictionary<string, Type>? names) &&
        names.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(name, out Type? type) ? type : null;

    internal static RuntimeMethodCache? Methods(Type type) => _methods.GetValueOrDefault(type)?.Value;
}
