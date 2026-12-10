using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

namespace Glassworks.Core;

internal sealed class GlassworksContent
{
    private const string ItemNamespace = "Glassworks.ContentPack";
    private readonly Dictionary<string, JObject> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _textures = new(StringComparer.OrdinalIgnoreCase);

    public GlassworksContent(IModHelper helper)
    {
        foreach (string file in new[] { "items", "machines", "nodes", "ornament_sprites", "crafting_recipes", "forage" })
        {
            string path = Path.Combine(helper.DirectoryPath, "data", file + ".json");
            JObject document = JObject.Parse(File.ReadAllText(path).Replace("{{ModId}}", ItemNamespace));
            foreach (JToken change in document["Changes"] ?? throw new InvalidDataException($"Missing changes in {path}."))
            {
                string target = change.Value<string>("Target") ?? throw new InvalidDataException($"Missing target in {path}.");
                string key = change["TargetField"] is JArray fields
                    ? target + "/" + string.Join("/", fields.Select(field => field.Value<string>()))
                    : target;
                _entries.Add(key, change["Entries"] as JObject
                    ?? throw new InvalidDataException($"Missing entries for {target} in {path}."));
            }
        }

        foreach (string texture in new[] { "silica_node", "sandstone_node", "glass_node", "objects", "stained_glass", "sea_glass", "machines" })
            _textures.Add("Mods/" + ItemNamespace + "/" + texture, "assets/" + texture + ".png");
    }

    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string name = e.NameWithoutLocale.Name;
        if (_textures.TryGetValue(name, out string? texture))
            e.LoadFromModFile<Texture2D>(texture, AssetLoadPriority.Medium);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset => AddEntries(asset.AsDictionary<string, ObjectData>().Data, _entries["Data/Objects"]), AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
            e.Edit(asset => AddEntries(asset.AsDictionary<string, BigCraftableData>().Data, _entries["Data/BigCraftables"]), AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Machines"))
            e.Edit(asset => AddEntries(asset.AsDictionary<string, MachineData>().Data, _entries["Data/Machines"]), AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(asset => AddEntries(asset.AsDictionary<string, string>().Data, _entries["Data/CraftingRecipes"]), AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Locations"))
            e.Edit(asset =>
            {
                var forage = asset.AsDictionary<string, LocationData>().Data["Beach"].Forage;
                foreach (JProperty entry in _entries["Data/Locations/Beach/Forage"].Properties())
                {
                    var value = entry.Value.ToObject<SpawnForageData>() ?? throw new InvalidDataException($"Invalid forage {entry.Name}.");
                    int index = forage.FindIndex(item => item.Id == entry.Name);
                    if (index >= 0)
                        forage[index] = value;
                    else
                        forage.Add(value);
                }
            }, AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
            e.Edit(asset =>
            {
                var items = asset.AsDictionary<string, ShopData>().Data["Carpenter"].Items;
                foreach (JProperty entry in _entries["Data/Shops/Carpenter/Items"].Properties())
                {
                    var value = entry.Value.ToObject<ShopItemData>() ?? throw new InvalidDataException($"Invalid shop item {entry.Name}.");
                    int index = items.FindIndex(item => item.Id == entry.Name);
                    if (index >= 0)
                        items[index] = value;
                    else
                        items.Add(value);
                }
            }, AssetEditPriority.Late);
        else if (e.NameWithoutLocale.IsEquivalentTo("Mods/mistyspring.ItemExtensions/Resources")
            || e.NameWithoutLocale.IsEquivalentTo("mushymato.DISCO/Data/" + ItemNamespace))
            e.Edit(asset => AddFrameworkEntries(asset.GetData<IDictionary>(), _entries[name]), AssetEditPriority.Late);
    }

    private static void AddEntries<T>(IDictionary<string, T> destination, JObject entries)
    {
        foreach (JProperty entry in entries.Properties())
            destination[entry.Name] = entry.Value.ToObject<T>() ?? throw new InvalidDataException($"Invalid entry {entry.Name}.");
    }

    private static void AddFrameworkEntries(IDictionary destination, JObject entries)
    {
        Type type = destination.GetType().GetGenericArguments()[1];
        foreach (JProperty entry in entries.Properties())
            destination[entry.Name] = entry.Value.ToObject(type) ?? throw new InvalidDataException($"Invalid entry {entry.Name}.");
    }
}
