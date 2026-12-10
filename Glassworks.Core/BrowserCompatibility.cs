using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.ItemTypeDefinitions;
using SObject = StardewValley.Object;

namespace Glassworks.Core;

internal static class BrowserCompatibility
{
    private static readonly Dictionary<MethodBase, Func<object, SObject, IItemDataDefinition, object>> VariantAppenders = new();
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

        var append = AccessTools.Method(typeof(BrowserCompatibility), nameof(AppendVariantsResult))
            .MakeGenericMethod(entryType);
        VariantAppenders[method!] = append.CreateDelegate<Func<object, SObject, IItemDataDefinition, object>>();
        harmony.Patch(method, postfix: new HarmonyMethod(typeof(BrowserCompatibility), nameof(AddVariantsPostfix)));
        monitor.Log($"Enabled Glassworks variants in {browserName}.", LogLevel.Debug);
    }

    // Harmony loses closed generic method arguments when another mod rebuilds the same patch chain.
    private static void AddVariantsPostfix(MethodBase __originalMethod, SObject? item, IItemDataDefinition itemType, ref object __result)
    {
        if (item == null)
            return;

        __result = VariantAppenders[__originalMethod](__result, item, itemType);
    }

    private static object AppendVariantsResult<T>(object original, SObject input, IItemDataDefinition itemType)
        where T : class => AppendVariants((IEnumerable<T>)original, input, itemType);

    private static IEnumerable<T> AppendVariants<T>(IEnumerable<T> original, SObject input, IItemDataDefinition itemType)
        where T : class
    {
        foreach (T entry in original)
            yield return entry;

        foreach (SObject ingredient in GetVariantInputs(input))
        foreach (string machineId in MachineIds)
        {
            var machine = ItemRegistry.Create<SObject>(machineId);
            MachineData data = machine.GetMachineData()
                ?? throw new InvalidOperationException($"Glassworks machine {machineId} has no machine data.");
            if (!MachineDataUtility.TryGetMachineOutputRule(machine, data, MachineOutputTrigger.ItemPlacedInMachine,
                ingredient, Game1.player, Game1.currentLocation, out MachineOutputRule rule, out _, out _, out _))
                continue;

            MachineItemOutput output = rule.OutputItem.Single();
            if (output.ItemId != "(O)Glassworks.ContentPack_StainedGlass"
                && output.ItemId != "(O)Glassworks.ContentPack_GlassDragon"
                && output.ItemId != "(O)Glassworks.ContentPack_GildedChalice")
                continue;

            Func<T, Item> createItem = entry => CreateProduct(machine, output, ingredient);
            string variantId = output.PreserveId == "DROP_IN_PRESERVE" ? ingredient.GetPreservedItemId() : ingredient.ItemId;
            yield return (T)Activator.CreateInstance(typeof(T), itemType.Identifier,
                output.ItemId.Substring(itemType.Identifier.Length) + "/" + variantId, createItem)!;
        }
    }

    private static IEnumerable<SObject> GetVariantInputs(SObject input)
    {
        yield return input;

        var maker = ItemRegistry.Create<SObject>("(BC)Glassworks.ContentPack_StainedGlassMaker");
        MachineData data = maker.GetMachineData()
            ?? throw new InvalidOperationException("The Stained Glass Maker has no machine data.");
        if (MachineDataUtility.TryGetMachineOutputRule(maker, data, MachineOutputTrigger.ItemPlacedInMachine,
            input, Game1.player, Game1.currentLocation, out MachineOutputRule rule, out _, out _, out _))
        {
            MachineItemOutput output = rule.OutputItem.Single();
            if (output.ItemId == "(O)Glassworks.ContentPack_StainedGlass")
                yield return CreateProduct(maker, output, input);
        }
    }

    private static SObject CreateProduct(SObject machine, MachineItemOutput output, SObject input) =>
        MachineDataUtility.GetOutputItem(machine, output, input, Game1.player, true, out _) as SObject
            ?? throw new InvalidOperationException($"Glassworks machine {machine.QualifiedItemId} failed to create a product for {input.QualifiedItemId}.");
}
