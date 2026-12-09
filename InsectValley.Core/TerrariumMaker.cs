using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.Internal;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace CarnivorousPlants.Core;

public static class TerrariumMaker
{
    internal const string QueryId = "InsectValley.Core_TERRARIUM";

    internal static IEnumerable<ItemQueryResult> ResolveOutput(
        string key,
        string arguments,
        ItemQueryContext context,
        bool avoidRepeat,
        HashSet<string> avoidItemIds,
        Action<string, string> logError
    )
    {
        string[] args = ItemQueryResolver.Helpers.SplitArguments(arguments);
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
            return ItemQueryResolver.Helpers.ErrorResult(key, arguments, logError, "must specify one flavor ingredient object ID");

        if (ItemRegistry.Create(args[0], allowNull: true) is not SObject input)
            return ItemQueryResolver.Helpers.ErrorResult(key, arguments, logError, "must specify a valid flavor ingredient object ID");

        // Like FLAVORED_ITEM, accept any object for previews; the machine trigger restricts actual inputs to insects.
        ParsedItemData itemData = ItemRegistry.GetDataOrErrorItem(input.QualifiedItemId);
        Texture2D texture = itemData.GetTexture();
        Rectangle source = itemData.GetSourceRect();
        var pixels = new Color[source.Width * source.Height];
        texture.GetData(0, source, pixels, 0, pixels.Length);

        return new[] { new ItemQueryResult(new ColoredObject("InsectValley.Core_Terrarium", 1, GetInsectColor(pixels))) };
    }

    internal static Item CreateProduct(SObject input)
    {
        if (!input.HasContextTag("carnivorousplants_insect"))
            throw new InvalidOperationException("The Terrarium Maker requires an insect object as input.");

        var machine = ItemRegistry.Create<SObject>("(BC)InsectValley.Core_TerrariumMaker");
        MachineData data = machine.GetMachineData()
            ?? throw new InvalidOperationException("The Terrarium Maker has no machine data.");
        MachineItemOutput output = data.OutputRules.Single().OutputItem.Single();
        return MachineDataUtility.GetOutputItem(machine, output, input, Game1.player, true, out _);
    }

    internal static Color GetInsectColor(Color[] pixels)
    {
        Color? color = AverageVisiblePixels(pixels, 60) ?? AverageVisiblePixels(pixels, 0);
        return color ?? throw new InvalidOperationException("The insect sprite has no visible pixels for a terrarium tint.");
    }

    private static Color? AverageVisiblePixels(Color[] pixels, int minimumBrightness)
    {
        long red = 0;
        long green = 0;
        long blue = 0;
        int count = 0;
        foreach (Color pixel in pixels)
        {
            if (pixel.A < 128 || Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) < minimumBrightness)
                continue;

            red += pixel.R;
            green += pixel.G;
            blue += pixel.B;
            count++;
        }

        return count == 0 ? null : new Color((int)(red / count), (int)(green / count), (int)(blue / count));
    }
}
