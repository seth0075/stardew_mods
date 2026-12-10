using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using SObject = StardewValley.Object;

namespace CarnivorousPlants.Core;

internal static class TerrariumBrowserCompatibility
{
    private static Func<object, SObject, IItemDataDefinition, object>? _appendVariants;

    public static void Apply(string harmonyId, IModRegistry registry, IMonitor monitor)
    {
        if (!registry.IsLoaded("CJBok.ItemSpawner"))
            return;

        Type? repository = AccessTools.TypeByName("CJBItemSpawner.Framework.ItemData.ItemRepository");
        var method = AccessTools.Method(repository, "GetFlavoredObjectVariants",
            new[] { typeof(ObjectDataDefinition), typeof(SObject), typeof(IItemDataDefinition) });
        Type? entryType = method?.ReturnType.IsGenericType == true
            && method.ReturnType.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                ? method.ReturnType.GetGenericArguments()[0]
                : null;
        if (entryType == null
            || entryType.GetConstructor(new[] { typeof(string), typeof(string), typeof(Func<,>).MakeGenericType(entryType, typeof(Item)) }) == null)
        {
            monitor.Log("Couldn't enable CJB Item Spawner terrarium variants: its item repository has an incompatible format.", LogLevel.Warn);
            return;
        }

        var append = AccessTools.Method(typeof(TerrariumBrowserCompatibility), nameof(AppendVariants))
            .MakeGenericMethod(entryType);
        _appendVariants = append.CreateDelegate<Func<object, SObject, IItemDataDefinition, object>>();
        new Harmony(harmonyId).Patch(method,
            postfix: new HarmonyMethod(typeof(TerrariumBrowserCompatibility), nameof(AddVariants_Postfix)));
        monitor.Log("Enabled insect terrarium variants in CJB Item Spawner.", LogLevel.Debug);
    }

    // Keep the Harmony entry point non-generic so it can coexist with Glassworks' postfix.
    private static void AddVariants_Postfix(SObject? item, IItemDataDefinition itemType, ref object __result)
    {
        if (item == null || !item.HasContextTag("carnivorousplants_insect"))
            return;

        __result = _appendVariants!(__result, item, itemType);
    }

    private static object AppendVariants<T>(object original, SObject item, IItemDataDefinition itemType)
        where T : class
    {
        Func<T, Item> createItem = _ => TerrariumMaker.CreateProduct(item);
        var entry = (T)Activator.CreateInstance(
            typeof(T), itemType.Identifier, "InsectValley.Core_Terrarium/" + item.ItemId, createItem
        )!;
        return ((IEnumerable<T>)original).Append(entry);
    }
}
