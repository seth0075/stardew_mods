using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using StardewModdingAPI;

if (args.Length != 2)
    throw new ArgumentException("Expected the Stardew Valley directory and the directory containing CJBItemSpawner and LookupAnything.");

string gamePath = Path.GetFullPath(args[0]);
string modsPath = Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (string folder in new[] { gamePath, Path.Combine(gamePath, "smapi-internal") })
    {
        string path = Path.Combine(folder, name.Name + ".dll");
        if (File.Exists(path))
            return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }
    return null;
};

Assembly cjb = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(modsPath, "CJBItemSpawner", "CJBItemSpawner.dll"));
Assembly lookup = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(modsPath, "LookupAnything", "LookupAnything.dll"));
Type glassworks = typeof(Glassworks.Core.ModEntry).Assembly.GetType("Glassworks.Core.BrowserCompatibility", throwOnError: true)!;
Type insects = typeof(CarnivorousPlants.Core.ModEntry).Assembly.GetType("CarnivorousPlants.Core.TerrariumBrowserCompatibility", throwOnError: true)!;
var registry = DispatchProxy.Create<IModRegistry, RegistryProxy>();
var monitor = DispatchProxy.Create<IMonitor, MonitorProxy>();
var repositories = new[]
{
    (Assembly: cjb, Name: "CJBItemSpawner.Framework.ItemData.ItemRepository"),
    (Assembly: lookup, Name: "Pathoschild.Stardew.Common.Items.ItemRepository")
};
const string glassworksOwner = "Glassworks.Tests.BrowserCompatibility.Glassworks";
const string insectOwner = "Glassworks.Tests.BrowserCompatibility.Insects";

foreach (bool reverse in new[] { false, true })
{
    try
    {
        Type[] order = reverse ? new[] { insects, glassworks } : new[] { glassworks, insects };
        foreach (Type integration in order)
        {
            string owner = integration == glassworks ? glassworksOwner : insectOwner;
            integration.GetMethod("Apply")!.Invoke(null, new object[] { owner, registry, monitor });
        }

        foreach (var repository in repositories)
        {
            Type type = repository.Assembly.GetType(repository.Name, throwOnError: true)!;
            MethodInfo target = type.GetMethod("GetFlavoredObjectVariants", BindingFlags.Instance | BindingFlags.NonPublic)!;
            string[] owners = Harmony.GetPatchInfo(target).Postfixes.Select(patch => patch.owner).ToArray();
            if (owners.Count(owner => owner == glassworksOwner) != 1
                || owners.Count(owner => owner == insectOwner) != (repository.Assembly == cjb ? 1 : 0))
                throw new InvalidOperationException($"Missing or duplicate browser patches on {repository.Name}.");

            object instance = Activator.CreateInstance(type)!;
            var result = (IEnumerable)target.Invoke(instance, new object?[] { null, null, null })!;
            if (result.Cast<object>().Any())
                throw new InvalidOperationException($"Null input no longer returns an empty result in {repository.Name}.");
        }
        Console.WriteLine($"PASS: browser patches register and execute with {(reverse ? "Insect Valley" : "Glassworks")} first.");
    }
    finally
    {
        new Harmony(insectOwner).UnpatchAll(insectOwner);
        new Harmony(glassworksOwner).UnpatchAll(glassworksOwner);
    }
}

public class RegistryProxy : DispatchProxy
{
    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        method!.Name == "IsLoaded" ? true : throw new NotSupportedException(method.Name);
}

public class MonitorProxy : DispatchProxy
{
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.Name != "Log")
            throw new NotSupportedException(method.Name);
        if (args![1] is LogLevel level && level >= LogLevel.Warn)
            throw new InvalidOperationException(args[0]?.ToString());
        return null;
    }
}
