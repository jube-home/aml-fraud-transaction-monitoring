using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 2)
{
    Console.Error.WriteLine("usage: dotnet run ci/TestClasses.cs -- <Jube.Tests.dll> <classes.txt>");
    return 2;
}

var assemblyPath = Path.GetFullPath(args[0]);
var directory = Path.GetDirectoryName(assemblyPath)!;
var context = new AssemblyLoadContext("tests", isCollectible: true);
context.Resolving += (loadContext, name) =>
{
    var candidate = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(candidate) ? loadContext.LoadFromAssemblyPath(candidate) : null;
};

var assembly = context.LoadFromAssemblyPath(assemblyPath);

Type?[] types;
try
{
    types = assembly.GetTypes();
}
catch (ReflectionTypeLoadException exception)
{
    types = exception.Types;
}

static bool IsTestAttribute(Type? type)
{
    for (; type is not null; type = type.BaseType)
    {
        if (type.FullName is "Xunit.FactAttribute") return true;
    }

    return false;
}

static bool HasTests(Type type)
{
    const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
    {
        foreach (var method in current.GetMethods(flags | BindingFlags.DeclaredOnly))
        {
            if (method.GetCustomAttributesData().Any(a => IsTestAttribute(a.AttributeType))) return true;
        }
    }

    return false;
}

var classes = types
    .Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false })
    .Where(t => HasTests(t!))
    .Select(t => t!.FullName!)
    .Distinct()
    .OrderBy(n => n, StringComparer.Ordinal)
    .ToList();

if (classes.Count == 0)
{
    Console.Error.WriteLine($"No test classes found in {assemblyPath}.");
    return 1;
}

File.WriteAllLines(args[1], classes);
Console.WriteLine($"{classes.Count} test classes.");
return 0;
