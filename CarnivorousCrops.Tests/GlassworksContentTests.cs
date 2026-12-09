using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace CarnivorousCrops.Tests;

public sealed class GlassworksContentTests
{
    private const string Prefix = "{{ModId}}_";
    private const string ObjectPrefix = "(O)" + Prefix;

    [Fact]
    public void NativeMachinesHaveDistinctInputsAndConsumeOnlyOneFuelItem()
    {
        var machines = ReadEntries("machines.json", "Data/Machines");
        var fuels = new Dictionary<string, string?>
        {
            ["GlassKiln"] = "(O)382",
            ["GlassInfuser"] = ObjectPrefix + "Glass",
            ["GlassblowingStation"] = ObjectPrefix + "ColoredGlass",
            ["GlassworkingStation"] = ObjectPrefix + "ColoredGlass",
            ["StainedGlassMaker"] = null,
            ["OrnamentalGlassForge"] = ObjectPrefix + "IridescentGlass"
        };
        Assert.Equal(fuels.Count, machines.Count);
        foreach (var (name, fuelId) in fuels)
        {
            JsonElement machine = machines["(BC)" + Prefix + name];
            if (fuelId == null)
                Assert.False(machine.TryGetProperty("AdditionalConsumedItems", out _));
            else
            {
                JsonElement fuel = Assert.Single(machine.GetProperty("AdditionalConsumedItems").EnumerateArray());
                Assert.Equal(fuelId, fuel.GetProperty("ItemId").GetString());
                Assert.Equal(1, fuel.GetProperty("RequiredCount").GetInt32());
            }

            var inputs = new HashSet<string>();
            foreach (JsonElement rule in machine.GetProperty("OutputRules").EnumerateArray())
            {
                foreach (JsonElement trigger in rule.GetProperty("Triggers").EnumerateArray())
                {
                    string input = trigger.GetProperty("RequiredItemId").GetString()!;
                    Assert.True(inputs.Add(input), $"Ambiguous input {input} in {name}.");
                    Assert.Equal("ItemPlacedInMachine", trigger.GetProperty("Trigger").GetString());
                    Assert.NotEqual(fuelId, input);
                    if (name != "GlassKiln")
                        Assert.Equal(name == "StainedGlassMaker" ? 5 : 1, trigger.GetProperty("RequiredCount").GetInt32());
                }
                JsonElement output = Assert.Single(rule.GetProperty("OutputItem").EnumerateArray());
                Assert.False(output.TryGetProperty("OutputMethod", out _));
                Assert.False(output.TryGetProperty("CustomData", out _));
            }
        }
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(ContentPath("manifest.json")));
        Assert.DoesNotContain(manifest.RootElement.GetProperty("Dependencies").EnumerateArray(),
            item => item.GetProperty("UniqueID").GetString() == "selph.ExtraMachineConfig");
    }

    [Fact]
    public void ForgeUsesExactlyTheApprovedGemsAndBarsWithInputScaledProducts()
    {
        JsonElement forge = ReadEntries("machines.json", "Data/Machines")["(BC)" + Prefix + "OrnamentalGlassForge"];
        JsonElement[] rules = forge.GetProperty("OutputRules").EnumerateArray().ToArray();
        JsonElement[] dragons = ProductRules(rules, "GlassDragon");
        JsonElement[] chalices = ProductRules(rules, "GildedChalice");
        int[] gems =
        {
            60, 62, 64, 66, 68, 70, 72, 80, 82, 84, 86,
            538, 539, 540, 541, 542, 543, 544, 545, 546, 547, 548, 549, 550,
            552, 553, 554, 555, 559, 560, 561, 562, 563, 564, 565, 566, 575, 577, 578, 797
        };
        Assert.Equal(gems.Select(id => "(O)" + id).OrderBy(id => id),
            dragons.SelectMany(Inputs).OrderBy(id => id));
        Assert.Equal(new[] { "(O)334", "(O)335", "(O)336", "(O)337", "(O)910" },
            chalices.SelectMany(Inputs));
        JsonElement orb = Assert.Single(rules, rule =>
            rule.GetProperty("OutputItem")[0].GetProperty("ItemId").GetString() == ObjectPrefix + "CelestialOrb");
        Assert.Equal(new[] { "(O)74" }, Inputs(orb));

        foreach (JsonElement rule in dragons.Concat(chalices))
        {
            string input = Assert.Single(Inputs(rule));
            JsonElement output = Assert.Single(rule.GetProperty("OutputItem").EnumerateArray());
            string product = output.GetProperty("ItemId").GetString()!.Contains("_GlassDragon_")
                ? "GlassDragon" : "GildedChalice";
            Assert.Equal(ObjectPrefix + product + "_" + input.Substring(3), output.GetProperty("ItemId").GetString());
            Assert.Equal("DROP_IN", output.GetProperty("PreserveId").GetString());
            Assert.True(output.GetProperty("CopyPrice").GetBoolean());
            Assert.Contains("{0}", output.GetProperty("ObjectInternalName").GetString()!);
            Assert.Equal("%PRESERVED_DISPLAY_NAME " + (product == "GlassDragon" ? "Glass Dragon" : "Gilded Chalice"),
                output.GetProperty("ObjectDisplayName").GetString());
            JsonElement modifiers = output.GetProperty("PriceModifiers");
            Assert.Equal("Multiply", modifiers[0].GetProperty("Modification").GetString());
            Assert.Equal(3, modifiers[0].GetProperty("Amount").GetInt32());
            Assert.Equal("Add", modifiers[1].GetProperty("Modification").GetString());
            Assert.Equal(350, modifiers[1].GetProperty("Amount").GetInt32());
            Assert.False(output.TryGetProperty("CopyQuality", out _));
            Assert.False(output.TryGetProperty("CopyColor", out _));
        }
        Assert.Equal(40, dragons.Length);
        Assert.Equal(5, chalices.Length);
        Assert.Equal(46, rules.Length);
    }

    [Fact]
    public void ColoredOrnamentsHaveDistinctCatalogEntriesAndValidSpriteTiles()
    {
        var items = ReadEntries("items.json", "Data/Objects");
        var variants = items.Where(item => item.Key.StartsWith(Prefix + "GlassDragon_", StringComparison.Ordinal)
            || item.Key.StartsWith(Prefix + "GildedChalice_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(45, variants.Length);
        Assert.Equal(45, variants.Select(item => item.Value.GetProperty("DisplayName").GetString()).Distinct().Count());
        Assert.Equal(Enumerable.Range(24, 45),
            variants.Select(item => item.Value.GetProperty("SpriteIndex").GetInt32()).OrderBy(index => index));
        foreach (var variant in variants)
        {
            Assert.Equal("Mods/{{ModId}}/objects", variant.Value.GetProperty("Texture").GetString());
            Assert.Equal(-26, variant.Value.GetProperty("Category").GetInt32());
        }
        byte[] png = File.ReadAllBytes(ContentPath("assets", "objects.png"));
        int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        Assert.Equal(128, width);
        Assert.Equal(144, height);
        Assert.All(items.Values.Where(item => item.GetProperty("Texture").GetString() == "Mods/{{ModId}}/objects"),
            item => Assert.InRange(item.GetProperty("SpriteIndex").GetInt32(), 0, width / 16 * (height / 16) - 1));
        Assert.DoesNotContain(Prefix + "GlassDragon", items.Keys);
        Assert.DoesNotContain(Prefix + "GildedChalice", items.Keys);
    }

    [Fact]
    public void FixedProductsMatchTheNewIngredientsAndPrices()
    {
        var expected = new Dictionary<string, (string Machine, string Input, int Price)>
        {
            ["AmberBottle"] = ("GlassblowingStation", "(O)68", 260),
            ["AzureVase"] = ("GlassblowingStation", "(O)62", 460),
            ["CrimsonGoblet"] = ("GlassblowingStation", "(O)64", 600),
            ["EmeraldBowl"] = ("GlassblowingStation", "(O)60", 600),
            ["AmethystDecanter"] = ("GlassblowingStation", "(O)66", 300),
            ["OpalescentVase"] = ("GlassblowingStation", "(O)72", 1600),
            ["GlassSongbird"] = ("GlassworkingStation", "(O)444", 600),
            ["GlassButterfly"] = ("GlassworkingStation", "(O)562", 650),
            ["GlassJellyfish"] = ("GlassworkingStation", ObjectPrefix + "SeaGlass", 180),
            ["GlassFlower"] = ("GlassworkingStation", "(O)595", 680),
            ["StainedGlassPanel"] = ("StainedGlassMaker", ObjectPrefix + "Glass", 375),
            ["MoonlightPanel"] = ("StainedGlassMaker", ObjectPrefix + "SeaGlass", 300),
            ["SunflowerPanel"] = ("StainedGlassMaker", ObjectPrefix + "ColoredGlass", 750),
            ["RosePanel"] = ("StainedGlassMaker", ObjectPrefix + "ReinforcedGlass", 1125),
            ["CathedralPanel"] = ("StainedGlassMaker", ObjectPrefix + "IridescentGlass", 2625),
            ["CelestialOrb"] = ("OrnamentalGlassForge", "(O)74", 6350)
        };
        var machines = ReadEntries("machines.json", "Data/Machines");
        var items = ReadEntries("items.json", "Data/Objects");
        foreach (var (product, expectedRecipe) in expected)
        {
            JsonElement rule = machines["(BC)" + Prefix + expectedRecipe.Machine].GetProperty("OutputRules")
                .EnumerateArray().Single(r => r.GetProperty("OutputItem")[0].GetProperty("ItemId").GetString() == ObjectPrefix + product);
            Assert.Equal(new[] { expectedRecipe.Input }, Inputs(rule));
            Assert.Equal(expectedRecipe.Price, items[Prefix + product].GetProperty("Price").GetInt32());
        }
        Assert.DoesNotContain(machines.Values.SelectMany(m => m.GetProperty("OutputRules").EnumerateArray()),
            rule => rule.GetProperty("OutputItem")[0].GetProperty("ItemId").GetString() == ObjectPrefix + "ButterflyPanel");
        Assert.Contains(Prefix + "ButterflyPanel", items.Keys);
    }

    [Fact]
    public void NewMachinesHaveCraftingRecipesShopFallbacksAndSpriteTiles()
    {
        var machines = ReadEntries("machines.json", "Data/BigCraftables");
        var recipes = ReadEntries("crafting_recipes.json", "Data/CraftingRecipes");
        Assert.Equal(machines.Keys.OrderBy(id => id), recipes.Keys.OrderBy(id => id));
        Assert.Equal(0, machines[Prefix + "GlassKiln"].GetProperty("SpriteIndex").GetInt32());
        Assert.Equal(1, machines[Prefix + "GlassworkingStation"].GetProperty("SpriteIndex").GetInt32());
        byte[] png = File.ReadAllBytes(ContentPath("assets", "machines.png"));
        Assert.Equal(96, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)));
        Assert.Equal(32, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
        Assert.Equal(Enumerable.Range(0, 6), machines.Values.Select(m => m.GetProperty("SpriteIndex").GetInt32()).OrderBy(i => i));
        var shopRecipes = ReadEntries("crafting_recipes.json", "Data/Shops");
        foreach (string machine in new[] { "GlassInfuser", "GlassblowingStation", "StainedGlassMaker", "OrnamentalGlassForge" })
        {
            JsonElement recipe = shopRecipes[Prefix + machine + "Recipe"];
            Assert.Equal("(BC)" + Prefix + machine, recipe.GetProperty("ItemId").GetString());
            Assert.True(recipe.GetProperty("IsRecipe").GetBoolean());
            Assert.Equal("true", recipes[Prefix + machine].GetString()!.Split('/')[3]);
        }
    }

    private static string[] Inputs(JsonElement rule) => rule.GetProperty("Triggers").EnumerateArray()
        .Select(trigger => trigger.GetProperty("RequiredItemId").GetString()!).ToArray();

    private static JsonElement[] ProductRules(IEnumerable<JsonElement> rules, string product) =>
        rules.Where(rule => rule.GetProperty("OutputItem")[0].GetProperty("ItemId").GetString()!
            .StartsWith(ObjectPrefix + product + "_", StringComparison.Ordinal)).ToArray();

    private static Dictionary<string, JsonElement> ReadEntries(string file, string target)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(ContentPath("data", file)));
        return document.RootElement.GetProperty("Changes").EnumerateArray()
            .Where(change => change.GetProperty("Target").GetString() == target)
            .SelectMany(change => change.GetProperty("Entries").EnumerateObject())
            .ToDictionary(entry => entry.Name, entry => entry.Value.Clone());
    }

    private static string ContentPath(params string[] parts) =>
        Path.Combine(new[] { AppContext.BaseDirectory, "Content", "Glassworks" }.Concat(parts).ToArray());
}
