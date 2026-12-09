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

        var postfix = AccessTools.Method(typeof(TerrariumBrowserCompatibility), nameof(AddVariants_Postfix))
            .MakeGenericMethod(entryType);
        new Harmony(harmonyId).Patch(method, postfix: new HarmonyMethod(postfix));
        monitor.Log("Enabled insect terrarium variants in CJB Item Spawner.", LogLevel.Debug);
    }

    private static void AddVariants_Postfix<T>(SObject? item, IItemDataDefinition itemType, ref IEnumerable<T> __result)
        where T : class
    {
        if (item == null || !item.HasContextTag("carnivorousplants_insect"))
            return;

        Func<T, Item> createItem = _ => TerrariumMaker.CreateProduct(item);
        var entry = (T)Activator.CreateInstance(
            typeof(T), itemType.Identifier, "InsectValley.Core_Terrarium/" + item.ItemId, createItem
        )!;
        __result = __result.Append(entry);
    }
}
