using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Shops;
using StardewValley.Inventories;
using StardewValley.Internal;
using StardewValley.Objects;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace CarnivorousPlants.GameAcceptanceTests;

public sealed class ModEntry : Mod
{
    private const string CropItemPrefix = "CarnivorousCrops.ContentPack_";
    private const string InsectItemPrefix = "InsectValley.Core_";
    private const string ObjectPrefix = "(O)";
    private const string ObjectCustomFieldPrefix = "InsectValley.Core/";
    private bool _hasRun;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.SaveLoaded += (_, _) => RunTestsOnce();
    }

    private void RunTestsOnce()
    {
        if (_hasRun)
            return;

        _hasRun = true;
        int passed = 0;
        int failed = 0;

        RunTest("insect and bait items load in the game", CheckInsectAndBaitItems, ref passed, ref failed);
        RunTest("crop schedules and harvest items load in the game", CheckCropSchedules, ref passed, ref failed);
        RunTest("artisan machines have the configured outputs", CheckArtisanMachineOutputs, ref passed, ref failed);
        RunTest("bug nets accept bait and reject insects as bait", CheckBugNetAttachmentRules, ref passed, ref failed);
        RunTest("all legendary insects load with legendary metadata", CheckLegendaryInsects, ref passed, ref failed);
        RunTest("terrarium maker produces distinct insect products", CheckTerrariumMaker, ref passed, ref failed);
        if (Helper.ModRegistry.IsLoaded("CJBok.ItemSpawner"))
            RunTest("CJB lists independently spawnable insect terrariums", CheckCjbTerrariumVariants, ref passed, ref failed);
        else
            Monitor.Log("SKIP CJB terrarium variants: CJB Item Spawner isn't installed.", LogLevel.Info);
        if (Helper.ModRegistry.IsLoaded("Glassworks.ContentPack"))
        {
            RunTest("unified Glassworks loads its content", CheckGlassworksContent, ref passed, ref failed);
            RunTest("dragons consume stained glass and retain its gemstone", CheckGlassworksDragonChain, ref passed, ref failed);
            if (Helper.ModRegistry.IsLoaded("CJBok.ItemSpawner"))
                RunTest("CJB lists Glassworks product variants", () =>
                    CheckGlassworksBrowserVariants("CJBItemSpawner", "CJBItemSpawner.Framework.ItemData.ItemRepository"), ref passed, ref failed);
            if (Helper.ModRegistry.IsLoaded("Pathoschild.LookupAnything"))
                RunTest("Lookup Anything lists Glassworks product variants", () =>
                    CheckGlassworksBrowserVariants("LookupAnything", "Pathoschild.Stardew.Common.Items.ItemRepository"), ref passed, ref failed);
        }
        if (Helper.ModRegistry.IsLoaded("DazUki.UIInfoSuite2Alt"))
            RunTest("UI Info Suite previews insect terrarium products", CheckTerrariumTooltips, ref passed, ref failed);
        else
            Monitor.Log("SKIP terrarium tooltips: UI Info Suite 2 Alternative isn't installed.", LogLevel.Info);

        Monitor.Log(
            $"Acceptance suite complete: {passed} passed, {failed} failed.",
            failed == 0 ? LogLevel.Info : LogLevel.Error
        );
    }

    private void CheckGlassworksContent()
    {
        const string prefix = "Glassworks.ContentPack_";
        Require(CreateObject("(O)" + prefix + "SeaGlass").ItemId == prefix + "SeaGlass",
            "Glassworks Sea Glass is missing.");
        Require(CreateObject("(BC)" + prefix + "GlassKiln").GetMachineData() != null,
            "Glassworks Kiln data is missing.");
        var locations = Helper.GameContent.Load<Dictionary<string, LocationData>>("Data/Locations");
        Require(locations["Beach"].Forage.Any(item => item.Id == prefix + "SeaGlass"),
            "Glassworks Beach forage is missing.");
        var shops = Helper.GameContent.Load<Dictionary<string, ShopData>>("Data/Shops");
        Require(shops["Carpenter"].Items.Count(item => item.Id.StartsWith(prefix)) == 4,
            "Glassworks machine recipes are missing from Robin's shop.");
        foreach (string texture in new[] { "silica_node", "sandstone_node", "glass_node", "objects", "stained_glass", "sea_glass", "machines" })
            Require(Helper.GameContent.Load<Texture2D>("Mods/Glassworks.ContentPack/" + texture).Width > 0,
                $"Glassworks texture {texture} is missing.");

        CheckFrameworkEntries("ItemExtensions", "ItemExtensions.Models.ResourceData",
            "Mods/mistyspring.ItemExtensions/Resources", prefix + "SilicaNode", prefix + "SandstoneNode", prefix + "GlassNode");
        CheckFrameworkEntries("DynamicItemSpriteCompositor", "DynamicItemSpriteCompositor.Models.ItemSpriteRuleAtlas",
            "mushymato.DISCO/Data/Glassworks.ContentPack", "GlassDragon", "GildedChalice", "StainedGlass");
    }

    private void CheckFrameworkEntries(string assemblyName, string typeName, string assetName, params string[] keys)
    {
        Type valueType = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == assemblyName)
            .GetType(typeName, throwOnError: true)!;
        Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), valueType);
        MethodInfo load = typeof(IGameContentHelper).GetMethods().Single(method => method.Name == "Load"
            && method.GetParameters()[0].ParameterType == typeof(string));
        var data = (System.Collections.IDictionary)load.MakeGenericMethod(dictionaryType).Invoke(Helper.GameContent, new object[] { assetName })!;
        foreach (string key in keys)
            Require(data.Contains(key), $"Missing {key} in {assetName}.");
    }

    private static void CheckGlassworksBrowserVariants(string assemblyName, string repositoryName)
    {
        Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == assemblyName);
        Type type = assembly.GetType(repositoryName, throwOnError: true)!;
        object repository = Activator.CreateInstance(type)!;
        MethodInfo getVariants = type.GetMethod("GetFlavoredObjectVariants", BindingFlags.Instance | BindingFlags.NonPublic)!;
        IEnumerable<object> GetVariants(SObject input) =>
            ((System.Collections.IEnumerable)getVariants.Invoke(repository, new object[]
            {
                ItemRegistry.GetObjectTypeDefinition(), input, ItemRegistry.GetObjectTypeDefinition()
            })!).Cast<object>().Where(entry => entry != null);

        var counts = new Dictionary<string, int>();
        foreach (string machineId in new[] { "StainedGlassMaker", "OrnamentalGlassForge" })
        {
            SObject machine = CreateObject("(BC)Glassworks.ContentPack_" + machineId);
            var data = machine.GetMachineData() ?? throw new InvalidOperationException("Glassworks machine data is missing.");
            foreach (var rule in data.OutputRules)
            {
                string productId = rule.OutputItem.Single().ItemId;
                if (productId == "(O)Glassworks.ContentPack_CelestialOrb")
                    continue;
                foreach (var trigger in rule.Triggers)
                {
                    bool dragon = productId == "(O)Glassworks.ContentPack_GlassDragon";
                    string gemId = dragon
                        ? trigger.RequiredTags.Single().Substring("preserve_sheet_index_".Length)
                        : trigger.RequiredItemId;
                    SObject browserInput = CreateObject(gemId);
                    SObject input = dragon ? CreateStainedGlass(browserInput) : browserInput;
                    object[] entries = GetVariants(input).Where(entry =>
                        (string)entry.GetType().GetProperty("Id")!.GetValue(entry)! == productId.Substring(3) + "/" + browserInput.ItemId).ToArray();
                    Require(entries.Length == 1, $"{assemblyName} did not list exactly one {productId} for {input.Name}.");
                    var create = (Func<Item>)entries[0].GetType().GetProperty("CreateItem")!.GetValue(entries[0])!;
                    Item first = create();
                    Item second = create();
                    SObject expected = (SObject)MachineDataUtility.GetOutputItem(machine, rule.OutputItem.Single(), input, Game1.player, true, out _);
                    Require(!ReferenceEquals(first, second) && first is SObject actual
                        && actual.QualifiedItemId == expected.QualifiedItemId
                        && actual.GetPreservedItemId() == browserInput.ItemId
                        && actual.DisplayName == expected.DisplayName && actual.Price == expected.Price,
                        $"{assemblyName} created an incorrect variant for {input.Name}.");
                    counts[productId] = counts.GetValueOrDefault(productId) + 1;
                    if (dragon)
                        Require(GetVariants(browserInput).Count(entry =>
                            (string)entry.GetType().GetProperty("Id")!.GetValue(entry)! == productId.Substring(3) + "/" + browserInput.ItemId) == 1,
                            $"{assemblyName} did not discover the dragon through its stained-glass recipe.");
                }
            }
        }
        Require(counts.GetValueOrDefault("(O)Glassworks.ContentPack_GlassDragon") == 40
            && counts.GetValueOrDefault("(O)Glassworks.ContentPack_StainedGlass") == 40
            && counts.GetValueOrDefault("(O)Glassworks.ContentPack_GildedChalice") == 5,
            $"{assemblyName} has incorrect Glassworks variant counts.");
        var appleProducts = GetVariants(CreateObject("(O)613"))
            .Select(entry => ((Item)entry.GetType().GetProperty("Item")!.GetValue(entry)!).QualifiedItemId).ToArray();
        Require(appleProducts.Contains("(O)348") && appleProducts.Contains("(O)344"),
            $"{assemblyName} lost original wine or jelly variants.");
    }

    private static SObject CreateStainedGlass(SObject gem)
    {
        SObject maker = CreateObject("(BC)Glassworks.ContentPack_StainedGlassMaker");
        var data = maker.GetMachineData() ?? throw new InvalidOperationException("Stained Glass Maker data is missing.");
        Require(MachineDataUtility.TryGetMachineOutputRule(maker, data, MachineOutputTrigger.ItemPlacedInMachine,
            gem, Game1.player, Game1.currentLocation, out var rule, out _, out _, out _), $"No stained-glass recipe for {gem.ItemId}.");
        return (SObject)MachineDataUtility.GetOutputItem(maker, rule.OutputItem.Single(), gem, Game1.player, true, out _);
    }

    private static void CheckGlassworksDragonChain()
    {
        SObject forge = CreateObject("(BC)Glassworks.ContentPack_OrnamentalGlassForge");
        var data = forge.GetMachineData() ?? throw new InvalidOperationException("Glass Forge data is missing.");
        var dragonRule = data.OutputRules.Single(rule => rule.OutputItem.Single().ItemId == "(O)Glassworks.ContentPack_GlassDragon");
        SObject? previousDragon = null;
        foreach (var trigger in dragonRule.Triggers)
        {
            string gemId = trigger.RequiredTags.Single().Substring("preserve_sheet_index_".Length);
            SObject gem = CreateObject(gemId);
            SObject stainedGlass = CreateStainedGlass(gem);
            Require(MachineDataUtility.TryGetMachineOutputRule(forge, data, MachineOutputTrigger.ItemPlacedInMachine,
                stainedGlass, Game1.player, Game1.currentLocation, out var matched, out _, out _, out _) && matched.Id == dragonRule.Id,
                $"The forge rejected {gem.DisplayName} Stained Glass.");
            var dragon = (SObject)MachineDataUtility.GetOutputItem(forge, matched.OutputItem.Single(), stainedGlass, Game1.player, true, out _);
            Require(dragon.GetPreservedItemId() == gem.ItemId && dragon.DisplayName == gem.DisplayName + " Glass Dragon"
                && dragon.Price == 3 * stainedGlass.Price + 350 && dragon.Quality == 0,
                $"Incorrect dragon identity or price for {gem.DisplayName}.");
            Require(dragon.canStackWith(dragon.getOne()) && (previousDragon == null
                || (dragon.ItemId == previousDragon.ItemId && !dragon.canStackWith(previousDragon))),
                "Dragon variants must share shipping IDs but only stack with the same gemstone.");
            previousDragon = dragon;
            Require(!MachineDataUtility.TryGetMachineOutputRule(forge, data, MachineOutputTrigger.ItemPlacedInMachine,
                gem, Game1.player, Game1.currentLocation, out _, out _, out _, out _), "The forge still accepts raw gemstones.");
        }
        foreach (string? preservedId in new string?[] { null, "568", "74" })
        {
            SObject invalid = CreateObject("(O)Glassworks.ContentPack_StainedGlass");
            invalid.preservedParentSheetIndex.Value = preservedId;
            Require(!MachineDataUtility.TryGetMachineOutputRule(forge, data, MachineOutputTrigger.ItemPlacedInMachine,
                invalid, Game1.player, Game1.currentLocation, out _, out _, out _, out _), "The forge accepted unapproved stained glass.");
        }
    }

    private static void CheckTerrariumMaker()
    {
        SObject machine = CreateObject("(BC)" + InsectItemPrefix + "TerrariumMaker");
        var data = machine.GetMachineData()
            ?? throw new InvalidOperationException("Terrarium Maker has no machine data.");
        Require(data.AdditionalConsumedItems.Count == 1
            && data.AdditionalConsumedItems[0].ItemId == "(O)Glassworks.ContentPack_ReinforcedGlass"
            && data.AdditionalConsumedItems[0].RequiredCount == 1, "Terrarium Maker has incorrect glass requirements.");
        var rule = data.OutputRules.Single();
        Require(rule.MinutesUntilReady == 1440, "Terrarium Maker has the wrong processing time.");
        var previewOutputs = ItemQueryResolver.TryResolve(
            rule.OutputItem.Single(), new ItemQueryContext(), ItemQuerySearchMode.All,
            formatItemId: id => id.Replace("DROP_IN_ID", "0")
        );
        Require(rule.OutputItem.Single().OutputMethod == null,
            "UI Info Suite cannot preview outputs that use an OutputMethod.");
        Require(previewOutputs.Count == 1
            && previewOutputs[0].Item?.QualifiedItemId == ObjectPrefix + InsectItemPrefix + "Terrarium",
            "Recipe viewers cannot resolve the Terrarium Maker output from its item data.");

        SObject monarch = CreateObject(ObjectPrefix + InsectItemPrefix + "InsectMonarchButterfly");
        SObject tiger = CreateObject(ObjectPrefix + InsectItemPrefix + "InsectSwallowtailButterfly");
        var inventory = new Inventory { monarch };
        Require(!MachineDataUtility.HasAdditionalRequirements(inventory, data.AdditionalConsumedItems, out _),
            "Terrarium Maker accepted an inventory without reinforced glass.");
        inventory.Add(CreateObject("(O)Glassworks.ContentPack_ReinforcedGlass"));
        Require(MachineDataUtility.HasAdditionalRequirements(inventory, data.AdditionalConsumedItems, out _),
            "Terrarium Maker rejected reinforced glass.");
        bool Matches(Item item) => MachineDataUtility.TryGetMachineOutputRule(
            machine, data, MachineOutputTrigger.ItemPlacedInMachine, item, Game1.player,
            Game1.currentLocation, out _, out _, out _, out _
        );
        Require(Matches(monarch), "Terrarium Maker rejected an insect.");
        Require(!Matches(CreateObject("(O)390")), "Terrarium Maker accepted a non-insect.");
        ColoredObject CreateTerrarium(SObject insect)
        {
            Item output = MachineDataUtility.GetOutputItem(machine, rule.OutputItem.Single(), insect, Game1.player, true, out _);
            if (output is not ColoredObject terrarium)
                throw new InvalidOperationException("Terrarium Maker did not produce a colored terrarium.");
            Require(terrarium.GetPreservedItemId() == insect.ItemId, "Terrarium lost its insect identity.");
            Require(terrarium.DisplayName == insect.DisplayName + " Terrarium", "Terrarium has the wrong name.");
            Require(terrarium.Price == insect.Price * 3, "Terrarium has the wrong base price.");
            Require(terrarium.Category == -26, "Terrarium is not an artisan good.");
            return terrarium;
        }

        ColoredObject first = CreateTerrarium(monarch);
        ColoredObject second = CreateTerrarium(tiger);
        Require(first.color.Value != second.color.Value, "Different insects produced the same terrarium tint.");
        Require(!first.canStackWith(second), "Different insect terrariums can stack together.");
        Require(first.canStackWith(CreateTerrarium(monarch)), "Matching insect terrariums cannot stack.");
        Require(first.getOne().DisplayName == first.DisplayName, "A copied terrarium lost its insect name.");

        var errors = new List<string>();
        var invalidOutputs = ItemQueryResolver.TryResolve(
            "InsectValley.Core_TERRARIUM Missing.TerrariumIngredient", new ItemQueryContext(),
            logError: (_, message) => errors.Add(message)
        );
        Require(invalidOutputs.Length == 0 && errors.Count > 0, "Invalid terrarium queries weren't explicitly rejected.");
    }

    private static void CheckCjbTerrariumVariants()
    {
        Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CJBItemSpawner");
        Type type = assembly.GetType("CJBItemSpawner.Framework.ItemData.ItemRepository", throwOnError: true)!;
        object repository = Activator.CreateInstance(type)!;
        MethodInfo getVariants = type.GetMethod("GetFlavoredObjectVariants", BindingFlags.Instance | BindingFlags.NonPublic)!;

        IEnumerable<object> GetVariants(SObject input) =>
            ((System.Collections.IEnumerable)getVariants.Invoke(repository, new object[]
            {
                ItemRegistry.GetObjectTypeDefinition(), input, ItemRegistry.GetObjectTypeDefinition()
            })!).Cast<object>().Where(entry => entry != null);

        int checkedInsects = 0;
        foreach (var pair in Game1.objectData.Where(p => p.Value.ContextTags?.Contains("carnivorousplants_insect") == true))
        {
            SObject insect = CreateObject(ObjectPrefix + pair.Key);
            Item[] terrariums = GetVariants(insect)
                .Select(entry =>
                {
                    var create = (Func<Item>)entry.GetType().GetProperty("CreateItem")!.GetValue(entry)!;
                    Item first = create();
                    Item second = create();
                    Require(!ReferenceEquals(first, second), "CJB returned a shared mutable terrarium instance.");
                    return first;
                })
                .Where(item => item.QualifiedItemId == ObjectPrefix + InsectItemPrefix + "Terrarium")
                .ToArray();
            Require(terrariums.Length == 1, $"CJB didn't list exactly one terrarium for {insect.DisplayName}.");
            Require(terrariums[0] is ColoredObject output
                && output.GetPreservedItemId() == insect.ItemId
                && output.DisplayName == insect.DisplayName + " Terrarium"
                && output.Price == insect.Price * 3, $"CJB created an incorrect terrarium for {insect.DisplayName}.");
            checkedInsects++;
        }
        Require(checkedInsects == 268, $"Expected to check 268 CJB insect variants, checked {checkedInsects}.");

        var appleProducts = GetVariants(CreateObject("(O)613"))
            .Select(entry => (Item)entry.GetType().GetProperty("Item")!.GetValue(entry)!)
            .Select(item => item.QualifiedItemId).ToArray();
        Require(appleProducts.Contains("(O)348") && appleProducts.Contains("(O)344"),
            "CJB lost the original wine or jelly variants for fruit.");
    }

    private static void CheckTerrariumTooltips()
    {
        Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "UIInfoSuite2Alt");
        Type type = assembly.GetType("UIInfoSuite2Alt.Infrastructure.Helpers.ArtisanPriceHelper", throwOnError: true)!;
        MethodInfo getEntries = type.GetMethod("GetEntries")!;
        foreach (string insectId in new[] { "InsectMonarchButterfly", "InsectSwallowtailButterfly" })
        {
            SObject insect = CreateObject(ObjectPrefix + InsectItemPrefix + insectId);
            var entries = (System.Collections.IEnumerable)getEntries.Invoke(null, new object[] { insect, false })!;
            object? terrariumEntry = entries.Cast<object>().SingleOrDefault(entry =>
                (string)entry.GetType().GetField("MachineQualifiedId")!.GetValue(entry)! == "(BC)" + InsectItemPrefix + "TerrariumMaker");
            Require(terrariumEntry != null, $"UI Info Suite didn't preview a terrarium for {insect.DisplayName}.");
            Item output = (Item)terrariumEntry!.GetType().GetField("OutputItem")!.GetValue(terrariumEntry)!;
            Require(output is ColoredObject terrarium
                && terrarium.GetPreservedItemId() == insect.ItemId
                && terrarium.DisplayName == insect.DisplayName + " Terrarium"
                && terrarium.Price == insect.Price * 3, "The terrarium tooltip preview has incorrect product data.");
        }
    }

    private void RunTest(string name, Action test, ref int passed, ref int failed)
    {
        try
        {
            test();
            passed++;
            Monitor.Log($"PASS {name}", LogLevel.Info);
        }
        catch (Exception ex)
        {
            failed++;
            Monitor.Log($"FAIL {name}: {ex}", LogLevel.Error);
        }
    }

    private static void CheckInsectAndBaitItems()
    {
        int insectCount = Game1.objectData.Count(entry =>
            entry.Value.CustomFields?.ContainsKey(ObjectCustomFieldPrefix + "InsectType") == true
        );
        Require(insectCount == 268, $"Expected 268 loaded insect items, found {insectCount}.");

        Item monarch = CreateItem(ObjectPrefix + InsectItemPrefix + "InsectMonarchButterfly");
        Require(monarch.HasContextTag("carnivorousplants_insect"), "Monarch Butterfly is missing its insect tag.");
        Require(
            monarch.GetContextTags().Contains("carnivorousplants_insect"),
            "The loaded Monarch Butterfly doesn't expose its insect context tag."
        );

        Item proteinBait = CreateItem(ObjectPrefix + InsectItemPrefix + "ProteinBait");
        Require(proteinBait.HasContextTag("insect_bait"), "Protein Bait is missing its bait tag.");
    }

    private static void CheckCropSchedules()
    {
        var expectedCrops = new Dictionary<string, (string Harvest, string Seasons, int[] Phases, int RegrowDays)>
        {
            ["FlytrapSeeds"] = ("Flytrap", "spring,summer", new[] { 1, 2, 2, 3, 4 }, -1),
            ["PitcherSeeds"] = ("Pitcher", "summer", new[] { 2, 2, 3, 3, 4 }, -1),
            ["SundewSeeds"] = ("Sundew", "summer,fall", new[] { 1, 1, 2, 3, 3 }, -1),
            ["TrumpetSeeds"] = ("TrumpetTube", "spring,summer", new[] { 2, 2, 3, 3, 4 }, 5),
            ["ButterwortSeeds"] = ("ButterwortLeaf", "spring,fall", new[] { 1, 2, 2, 3, 4 }, 4),
            ["CobraSeeds"] = ("CobraHood", "summer,fall", new[] { 2, 3, 3, 4, 6 }, -1),
            ["AstralSeeds"] = ("AstralBlossom", "spring,summer,fall", new[] { 3, 5, 5, 7, 8 }, 14),
            ["AustralianPitcherSeeds"] = ("AustralianPitcher", "spring,fall", new[] { 2, 3, 3, 4, 4 }, -1),
            ["SunPitcherSeeds"] = ("SunPitcher", "summer", new[] { 2, 3, 4, 4, 5 }, 5),
            ["RainbowPlantSeeds"] = ("RainbowPlant", "spring,summer", new[] { 1, 2, 2, 3, 4 }, -1),
            ["BladderwortSeeds"] = ("Bladderwort", "spring,summer", new[] { 1, 2, 2, 2, 3 }, -1),
            ["DewyPineSeeds"] = ("DewyPine", "summer", new[] { 2, 2, 3, 3, 4 }, 5),
            ["WaterwheelPlantSeeds"] = ("WaterwheelPlant", "summer,fall", new[] { 2, 3, 3, 4, 4 }, 6)
        };

        Require(Game1.cropData.Count(key => key.Key.StartsWith(CropItemPrefix, StringComparison.Ordinal)) == expectedCrops.Count,
            "The loaded crop data has an unexpected number of Carnivorous Crops entries.");

        foreach (var (seedId, expected) in expectedCrops)
        {
            string qualifiedSeedId = CropItemPrefix + seedId;
            if (!Game1.cropData.TryGetValue(qualifiedSeedId, out var crop) || crop is null)
                throw new InvalidOperationException($"Missing crop data for {qualifiedSeedId}.");

            Require(crop.HarvestItemId == CropItemPrefix + expected.Harvest, $"Wrong harvest item for {qualifiedSeedId}.");
            Require(string.Join(",", crop.Seasons) == expected.Seasons, $"Wrong growing seasons for {qualifiedSeedId}.");
            Require(crop.DaysInPhase.SequenceEqual(expected.Phases), $"Wrong growth schedule for {qualifiedSeedId}.");
            Require(crop.RegrowDays == expected.RegrowDays, $"Wrong regrow period for {qualifiedSeedId}.");
            Require(
                Game1.objectData.ContainsKey(crop.HarvestItemId),
                $"Harvest item '{crop.HarvestItemId}' is missing from loaded object data."
            );
            CreateItem(ObjectPrefix + crop.HarvestItemId);
        }
    }

    private static void CheckArtisanMachineOutputs()
    {
        var expectedOutputs = new Dictionary<string, (string Input, int Minutes)>
        {
            ["FlytrapExtract"] = ("Flytrap", 1440),
            ["PitcherNectar"] = ("Pitcher", 1440),
            ["SundewResin"] = ("Sundew", 1080),
            ["TrumpetEssence"] = ("TrumpetTube", 1440),
            ["ButterwortMucilage"] = ("ButterwortLeaf", 1440),
            ["CobraSecretion"] = ("CobraHood", 2880),
            ["AstralEssence"] = ("AstralBlossom", 4320),
            ["CephalotusTincture"] = ("AustralianPitcher", 2880),
            ["SolarElixir"] = ("SunPitcher", 2880),
            ["IridescentElixir"] = ("RainbowPlant", 2880),
            ["BladderwortTincture"] = ("Bladderwort", 2160),
            ["DewdropElixir"] = ("DewyPine", 2880),
            ["AquaticTincture"] = ("WaterwheelPlant", 2880),
            ["FlytrapTincture"] = ("Flytrap", 2880),
            ["PitcherElixir"] = ("Pitcher", 2880),
            ["TrumpetCordial"] = ("TrumpetTube", 2880),
            ["CobraDistillate"] = ("CobraHood", 4320),
            ["CelestialElixir"] = ("AstralBlossom", 10080),
            ["SundewSyrup"] = ("Sundew", 2880),
            ["ButterwortJelly"] = ("ButterwortLeaf", 2880)
        };
        var actualOutputs = new Dictionary<string, (string Input, int Minutes)>(StringComparer.Ordinal);

        AddMachineOutputs(
            "(BC)" + CropItemPrefix + "BotanicalExtractor",
            actualOutputs
        );
        AddMachineOutputs("(BC)12", actualOutputs);
        AddMachineOutputs("(BC)15", actualOutputs);

        Require(actualOutputs.Count == expectedOutputs.Count,
            $"Expected {expectedOutputs.Count} custom machine outputs, found {actualOutputs.Count}.");

        foreach (var (output, expected) in expectedOutputs)
        {
            string qualifiedOutputId = ObjectPrefix + CropItemPrefix + output;
            string qualifiedInputId = ObjectPrefix + CropItemPrefix + expected.Input;
            Require(actualOutputs.TryGetValue(qualifiedOutputId, out var actual), $"Missing machine output {qualifiedOutputId}.");
            Require(actual.Input == qualifiedInputId, $"Wrong input configured for {qualifiedOutputId}.");
            Require(actual.Minutes == expected.Minutes, $"Wrong processing time configured for {qualifiedOutputId}.");
            CreateItem(qualifiedOutputId);
        }
    }

    private static void AddMachineOutputs(
        string machineItemId,
        IDictionary<string, (string Input, int Minutes)> outputs
    )
    {
        if (CreateItem(machineItemId) is not SObject machine)
            throw new InvalidOperationException($"'{machineItemId}' isn't a machine object.");

        var machineData = machine.GetMachineData()
            ?? throw new InvalidOperationException($"No machine data loaded for '{machineItemId}'.");

        foreach (var rule in machineData.OutputRules)
        {
            foreach (var output in rule.OutputItem)
            {
                if (!output.ItemId.StartsWith(ObjectPrefix + CropItemPrefix, StringComparison.Ordinal))
                    continue;

                var trigger = rule.Triggers.FirstOrDefault(item =>
                    !string.IsNullOrEmpty(item.RequiredItemId)
                ) ?? throw new InvalidOperationException($"Machine output '{output.ItemId}' has no item trigger.");

                Require(
                    outputs.TryAdd(output.ItemId, (trigger.RequiredItemId!, rule.MinutesUntilReady)),
                    $"Duplicate loaded machine output '{output.ItemId}'."
                );
                Require(output.MinStack == 1 && output.MaxStack == 1, $"Wrong output stack size for '{output.ItemId}'.");
                Require(trigger.RequiredCount == 1, $"Wrong required input count for '{output.ItemId}'.");
            }
        }
    }

    private static void CheckBugNetAttachmentRules()
    {
        SObject bait = CreateObject(ObjectPrefix + InsectItemPrefix + "ProteinBait");
        SObject insect = CreateObject(ObjectPrefix + InsectItemPrefix + "InsectMonarchButterfly");

        CheckNet("(T)" + InsectItemPrefix + "BugNet", bait, insect);
        CheckNet("(T)" + InsectItemPrefix + "IridiumBugNet", bait, insect);
    }

    private static void CheckNet(string itemId, SObject bait, SObject insect)
    {
        if (CreateItem(itemId) is not Tool net)
            throw new InvalidOperationException($"'{itemId}' couldn't be created as a tool.");

        Require(net.attachments.Length == 1, $"'{itemId}' should have exactly one bait slot.");
        Require(net.canThisBeAttached(bait), $"'{itemId}' rejected valid insect bait.");
        Require(!net.canThisBeAttached(insect), $"'{itemId}' accepted an insect as bait.");
    }

    private static void CheckLegendaryInsects()
    {
        string[] legendaryIds =
        {
            "InsectGlowingCaveButterfly",
            "InsectLavaButterfly",
            "InsectIceButterfly",
            "InsectDesertButterfly",
            "InsectVoidMoth",
            "InsectPrismaticButterfly"
        };

        int loadedLegendaryCount = Game1.objectData.Count(entry =>
            entry.Value.CustomFields is not null
            && entry.Value.CustomFields.TryGetValue(ObjectCustomFieldPrefix + "Rarity", out string? rarity)
            && rarity.Equals("legendary", StringComparison.OrdinalIgnoreCase)
        );
        Require(loadedLegendaryCount == legendaryIds.Length,
            $"Expected {legendaryIds.Length} loaded legendary insects, found {loadedLegendaryCount}.");

        foreach (string insectId in legendaryIds)
        {
            string itemId = InsectItemPrefix + insectId;
            if (!Game1.objectData.TryGetValue(itemId, out var data) || data is null)
                throw new InvalidOperationException($"Missing legendary insect '{itemId}'.");

            Require(
                data.CustomFields is not null
                    && data.CustomFields.TryGetValue(ObjectCustomFieldPrefix + "Rarity", out string? rarity)
                    && rarity.Equals("legendary", StringComparison.OrdinalIgnoreCase),
                $"'{itemId}' isn't marked legendary."
            );
            Require(
                data.CustomFields is not null
                    && data.CustomFields.TryGetValue(ObjectCustomFieldPrefix + "IsLegendary", out string? isLegendary)
                    && bool.TryParse(isLegendary, out bool parsed)
                    && parsed,
                $"'{itemId}' is missing the legendary flag."
            );
        }
    }

    private static Item CreateItem(string itemId)
    {
        return ItemRegistry.Create(itemId, allowNull: true)
            ?? throw new InvalidOperationException($"Item '{itemId}' couldn't be created.");
    }

    private static SObject CreateObject(string itemId)
    {
        return CreateItem(itemId) as SObject
            ?? throw new InvalidOperationException($"Item '{itemId}' isn't an object.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
