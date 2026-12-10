using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.ItemTypeDefinitions;
using SObject = StardewValley.Object;

namespace Glassworks.Core;

internal static class BrowserCompatibility
{
    private static readonly string[] MachineIds =
    {
        "(BC)Glassworks.ContentPack_StainedGlassMaker",
        "(BC)Glassworks.ContentPack_OrnamentalGlassForge"
    };

    public static void Apply(string harmonyId, IModRegistry registry, IMonitor monitor)
    {
        var harmony = new Harmony(harmonyId);
        ApplyBrowser(harmony, registry, monitor, "Pathoschild.LookupAnything",
            "Pathoschild.Stardew.Common.Items.ItemRepository", "Lookup Anything");
        ApplyBrowser(harmony, registry, monitor, "CJBok.ItemSpawner",
            "CJBItemSpawner.Framework.ItemData.ItemRepository", "CJB Item Spawner");
    }

    private static void ApplyBrowser(Harmony harmony, IModRegistry registry, IMonitor monitor,
        string modId, string repositoryName, string browserName)
    {
        if (!registry.IsLoaded(modId))
            return;

        Type? repository = AccessTools.TypeByName(repositoryName);
        var method = repository == null ? null : AccessTools.Method(repository, "GetFlavoredObjectVariants",
            new[] { typeof(ObjectDataDefinition), typeof(SObject), typeof(IItemDataDefinition) });
        Type? entryType = method?.ReturnType.IsGenericType == true
            && method.ReturnType.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                ? method.ReturnType.GetGenericArguments()[0]
                : null;
        if (entryType == null
            || entryType.GetConstructor(new[] { typeof(string), typeof(string), typeof(Func<,>).MakeGenericType(entryType, typeof(Item)) }) == null)
        {
            monitor.Log($"Couldn't enable {browserName} Glassworks variants: its item repository has an incompatible format.", LogLevel.Warn);
            return;
        }

        var postfix = AccessTools.Method(typeof(BrowserCompatibility), nameof(AddVariantsPostfix))
            .MakeGenericMethod(entryType);
        harmony.Patch(method, postfix: new HarmonyMethod(postfix));
        monitor.Log($"Enabled Glassworks variants in {browserName}.", LogLevel.Debug);
    }

    private static void AddVariantsPostfix<T>(SObject? item, IItemDataDefinition itemType, ref IEnumerable<T> __result)
        where T : class
    {
        if (item == null)
            return;

        __result = AppendVariants(__result, item, itemType);
    }

    private static IEnumerable<T> AppendVariants<T>(IEnumerable<T> original, SObject input, IItemDataDefinition itemType)
        where T : class
    {
        foreach (T entry in original)
            yield return entry;

        foreach (string machineId in MachineIds)
        {
            var machine = ItemRegistry.Create<SObject>(machineId);
            MachineData data = machine.GetMachineData()
                ?? throw new InvalidOperationException($"Glassworks machine {machineId} has no machine data.");
            if (!MachineDataUtility.TryGetMachineOutputRule(machine, data, MachineOutputTrigger.ItemPlacedInMachine,
                input, Game1.player, Game1.currentLocation, out MachineOutputRule rule, out _, out _, out _))
                continue;

            MachineItemOutput output = rule.OutputItem.Single();
            if (output.ItemId != "(O)Glassworks.ContentPack_StainedGlass"
                && output.ItemId != "(O)Glassworks.ContentPack_GlassDragon"
                && output.ItemId != "(O)Glassworks.ContentPack_GildedChalice")
                continue;

            Func<T, Item> createItem = entry => MachineDataUtility.GetOutputItem(machine, output, input, Game1.player, true, out _)
                ?? throw new InvalidOperationException($"Glassworks machine {machineId} failed to create a product for {input.QualifiedItemId}.");
            yield return (T)Activator.CreateInstance(typeof(T), itemType.Identifier,
                output.ItemId.Substring(itemType.Identifier.Length) + "/" + input.ItemId, createItem)!;
        }
    }
}
