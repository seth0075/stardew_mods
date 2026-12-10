using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace Glassworks.Tests;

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
            ["GlassblowingStation"] = ObjectPrefix + "Glass",
            ["GlassworkingStation"] = ObjectPrefix + "ColoredGlass",
            ["StainedGlassMaker"] = ObjectPrefix + "ColoredGlass",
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
                    string tags = trigger.TryGetProperty("RequiredTags", out var requiredTags)
                        ? string.Join(",", requiredTags.EnumerateArray().Select(tag => tag.GetString()))
                        : "";
                    Assert.True(inputs.Add(input + "/" + tags), $"Ambiguous input {input} in {name}.");
                    Assert.Equal("ItemPlacedInMachine", trigger.GetProperty("Trigger").GetString());
                    Assert.NotEqual(fuelId, input);
                    if (name != "GlassKiln")
                        Assert.Equal(1, trigger.GetProperty("RequiredCount").GetInt32());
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
    public void ForgeUsesApprovedStainedGlassAndBarsWithInputScaledProducts()
    {
        JsonElement forge = ReadEntries("machines.json", "Data/Machines")["(BC)" + Prefix + "OrnamentalGlassForge"];
        JsonElement[] rules = forge.GetProperty("OutputRules").EnumerateArray().ToArray();
        JsonElement dragon = Assert.Single(ProductRules(rules, "GlassDragon"));
        JsonElement chalice = Assert.Single(ProductRules(rules, "GildedChalice"));
        int[] gems =
        {
            60, 62, 64, 66, 68, 70, 72, 80, 82, 84, 86,
            538, 539, 540, 541, 542, 543, 544, 545, 546, 547, 548, 549, 550,
            552, 553, 554, 555, 559, 560, 561, 562, 563, 564, 565, 566, 575, 577, 578, 797
        };
        Assert.All(Inputs(dragon), input => Assert.Equal(ObjectPrefix + "StainedGlass", input));
        Assert.Equal(gems.Select(id => "preserve_sheet_index_" + id).OrderBy(id => id),
            dragon.GetProperty("Triggers").EnumerateArray().Select(trigger =>
                Assert.Single(trigger.GetProperty("RequiredTags").EnumerateArray()).GetString()).OrderBy(id => id));
        Assert.Equal(new[] { "(O)334", "(O)335", "(O)336", "(O)337", "(O)910" },
            Inputs(chalice));
        JsonElement orb = Assert.Single(rules, rule =>
            rule.GetProperty("OutputItem")[0].GetProperty("ItemId").GetString() == ObjectPrefix + "CelestialOrb");
        Assert.Equal(new[] { "(O)74" }, Inputs(orb));

        foreach (var (rule, product) in new[] { (dragon, "GlassDragon"), (chalice, "GildedChalice") })
        {
            JsonElement output = Assert.Single(rule.GetProperty("OutputItem").EnumerateArray());
            Assert.Equal(ObjectPrefix + product, output.GetProperty("ItemId").GetString());
            Assert.Equal(product == "GlassDragon" ? "DROP_IN_PRESERVE" : "DROP_IN", output.GetProperty("PreserveId").GetString());
            Assert.True(output.GetProperty("CopyPrice").GetBoolean());
            Assert.Contains("{0}", output.GetProperty("ObjectInternalName").GetString()!);
            Assert.Equal("%PRESERVED_DISPLAY_NAME %DISPLAY_NAME", output.GetProperty("ObjectDisplayName").GetString());
            JsonElement modifiers = output.GetProperty("PriceModifiers");
            Assert.Equal("Multiply", modifiers[0].GetProperty("Modification").GetString());
            Assert.Equal(3, modifiers[0].GetProperty("Amount").GetInt32());
            Assert.Equal("Add", modifiers[1].GetProperty("Modification").GetString());
            Assert.Equal(350, modifiers[1].GetProperty("Amount").GetInt32());
            Assert.False(output.TryGetProperty("CopyQuality", out _));
            Assert.False(output.TryGetProperty("CopyColor", out _));
        }
        Assert.Equal(3, rules.Length);
    }

    [Fact]
    public void ColoredOrnamentsShareShippingIdsAndMapEveryInputToItsOwnSprite()
    {
        var items = ReadEntries("items.json", "Data/Objects");
        var atlases = ReadEntries("ornament_sprites.json", "mushymato.DISCO/Data/{{ModId}}");
        var forge = ReadEntries("machines.json", "Data/Machines")["(BC)" + Prefix + "OrnamentalGlassForge"];
        var spriteIndexes = new List<int>();
        foreach (string product in new[] { "GlassDragon", "GildedChalice" })
        {
            JsonElement item = items[Prefix + product];
            Assert.Equal(-26, item.GetProperty("Category").GetInt32());
            Assert.Equal("Basic", item.GetProperty("Type").GetString());
            Assert.False(item.TryGetProperty("ExcludeFromShippingCollection", out var excluded) && excluded.GetBoolean());
            Assert.DoesNotContain(items.Keys, key => key.StartsWith(Prefix + product + "_", StringComparison.Ordinal));
            JsonElement atlas = atlases[product];
            Assert.Equal(Prefix + product, atlas.GetProperty("LocalItemId").GetString());
            Assert.Equal("(O)", atlas.GetProperty("TypeIdentifier").GetString());
            Assert.Equal("Mods/{{ModId}}/objects", Assert.Single(atlas.GetProperty("SourceTextures").EnumerateArray()).GetString());
            Assert.Equal(1, atlas.GetProperty("SourceSpritePerIndex").GetInt32());
            JsonElement recipe = Assert.Single(ProductRules(forge.GetProperty("OutputRules").EnumerateArray(), product));
            var inputIds = product == "GlassDragon"
                ? recipe.GetProperty("Triggers").EnumerateArray().Select(trigger =>
                    Assert.Single(trigger.GetProperty("RequiredTags").EnumerateArray()).GetString()!
                        .Substring("preserve_sheet_index_".Length)).OrderBy(id => id)
                : Inputs(recipe).Select(id => id.Substring(3)).OrderBy(id => id);
            var mappedInputs = new List<string>();
            foreach (JsonElement spriteRule in atlas.GetProperty("Rules").EnumerateArray())
            {
                string id = spriteRule.GetProperty("Id").GetString()!;
                mappedInputs.Add(id);
                Assert.Equal("id_o_" + id, Assert.Single(spriteRule.GetProperty("Preserve")
                    .GetProperty("RequiredContextTags").EnumerateArray()).GetString());
                spriteIndexes.Add(Assert.Single(spriteRule.GetProperty("SpriteIndexList").EnumerateArray()).GetInt32());
            }
            Assert.Equal(inputIds, mappedInputs.OrderBy(id => id));
        }
        Assert.Equal(Enumerable.Range(24, 45), spriteIndexes.OrderBy(index => index));
        byte[] png = File.ReadAllBytes(ContentPath("assets", "objects.png"));
        int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        Assert.Equal(128, width);
        Assert.Equal(144, height);
        Assert.All(items.Values.Where(item => item.GetProperty("Texture").GetString() == "Mods/{{ModId}}/objects"),
            item => Assert.InRange(item.GetProperty("SpriteIndex").GetInt32(), 0, width / 16 * (height / 16) - 1));
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(ContentPath("manifest.json")));
        JsonElement disco = Assert.Single(manifest.RootElement.GetProperty("Dependencies").EnumerateArray(),
            dep => dep.GetProperty("UniqueID").GetString() == "mushymato.DISCO");
        Assert.True(disco.GetProperty("IsRequired").GetBoolean());
    }

    [Fact]
    public void StainedGlassUsesTheGemsRequiredForDragonVariants()
    {
        var machines = ReadEntries("machines.json", "Data/Machines");
        JsonElement maker = machines["(BC)" + Prefix + "StainedGlassMaker"];
        JsonElement rule = Assert.Single(maker.GetProperty("OutputRules").EnumerateArray());
        JsonElement forge = machines["(BC)" + Prefix + "OrnamentalGlassForge"];
        JsonElement dragon = Assert.Single(ProductRules(forge.GetProperty("OutputRules").EnumerateArray(), "GlassDragon"));
        Assert.Equal(Inputs(rule).Select(id => "preserve_sheet_index_" + id.Substring(3)).OrderBy(id => id),
            dragon.GetProperty("Triggers").EnumerateArray().Select(trigger =>
                Assert.Single(trigger.GetProperty("RequiredTags").EnumerateArray()).GetString()).OrderBy(id => id));
        Assert.Equal(40, Inputs(rule).Length);
        Assert.Equal(480, rule.GetProperty("MinutesUntilReady").GetInt32());
        JsonElement output = Assert.Single(rule.GetProperty("OutputItem").EnumerateArray());
        Assert.Equal(ObjectPrefix + "StainedGlass", output.GetProperty("ItemId").GetString());
        Assert.Equal("{0} Stained Glass", output.GetProperty("ObjectInternalName").GetString());
        Assert.Equal("%PRESERVED_DISPLAY_NAME %DISPLAY_NAME", output.GetProperty("ObjectDisplayName").GetString());
        Assert.Equal("DROP_IN", output.GetProperty("PreserveId").GetString());
        Assert.True(output.GetProperty("CopyPrice").GetBoolean());
        JsonElement modifiers = output.GetProperty("PriceModifiers");
        Assert.Equal("Multiply", modifiers[0].GetProperty("Modification").GetString());
        Assert.Equal(2, modifiers[0].GetProperty("Amount").GetInt32());
        Assert.Equal("Add", modifiers[1].GetProperty("Modification").GetString());
        Assert.Equal(100, modifiers[1].GetProperty("Amount").GetInt32());
        Assert.False(output.TryGetProperty("CopyQuality", out _));
        Assert.False(output.TryGetProperty("OutputMethod", out _));
    }

    [Fact]
    public void StainedGlassVariantsHaveOneShippingEntryAndSpritePerIngredient()
    {
        var items = ReadEntries("items.json", "Data/Objects");
        foreach (string oldItem in new[] { "StainedGlassPanel", "SunflowerPanel", "RosePanel",
                     "MoonlightPanel", "ButterflyPanel", "CathedralPanel" })
            Assert.DoesNotContain(Prefix + oldItem, items.Keys);
        JsonElement item = items[Prefix + "StainedGlass"];
        Assert.Equal("Basic", item.GetProperty("Type").GetString());
        Assert.Equal(-26, item.GetProperty("Category").GetInt32());
        Assert.False(item.TryGetProperty("ExcludeFromShippingCollection", out var excluded) && excluded.GetBoolean());
        Assert.DoesNotContain(items.Keys, key => key.StartsWith(Prefix + "StainedGlass_", StringComparison.Ordinal));
        Assert.Equal("Mods/{{ModId}}/stained_glass", item.GetProperty("Texture").GetString());
        var atlas = ReadEntries("ornament_sprites.json", "mushymato.DISCO/Data/{{ModId}}")["StainedGlass"];
        Assert.Equal(Prefix + "StainedGlass", atlas.GetProperty("LocalItemId").GetString());
        Assert.Equal("Mods/{{ModId}}/stained_glass", Assert.Single(atlas.GetProperty("SourceTextures").EnumerateArray()).GetString());
        Assert.Equal(1, atlas.GetProperty("SourceSpritePerIndex").GetInt32());
        var machine = ReadEntries("machines.json", "Data/Machines")["(BC)" + Prefix + "StainedGlassMaker"];
        var inputIds = Inputs(Assert.Single(machine.GetProperty("OutputRules").EnumerateArray()))
            .Select(id => id.Substring(3)).OrderBy(id => id);
        var mappings = atlas.GetProperty("Rules").EnumerateArray().ToArray();
        Assert.Equal(inputIds, mappings.Select(mapping => mapping.GetProperty("Id").GetString()!).OrderBy(id => id));
        foreach (JsonElement mapping in mappings)
            Assert.Equal("id_o_" + mapping.GetProperty("Id").GetString(), Assert.Single(mapping.GetProperty("Preserve")
                .GetProperty("RequiredContextTags").EnumerateArray()).GetString());
        Assert.Equal(Enumerable.Range(0, 40), mappings.Select(mapping =>
            Assert.Single(mapping.GetProperty("SpriteIndexList").EnumerateArray()).GetInt32()).OrderBy(index => index));
        byte[] png = File.ReadAllBytes(ContentPath("assets", "stained_glass.png"));
        Assert.Equal(128, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)));
        Assert.Equal(80, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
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
            .Equals(ObjectPrefix + product, StringComparison.Ordinal)).ToArray();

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
