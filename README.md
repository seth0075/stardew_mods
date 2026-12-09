# Carnivorous Crops and Insect Valley

This repository contains three Stardew Valley mods. **Carnivorous Crops** adds unusual plants and ways to process their harvests. **Insect Valley** adds insects to catch with bait and bug nets, and requires Carnivorous Crops and Glassworks. **Glassworks** adds new mining nodes, glass materials, beach forage, and glassworking machines. Carnivorous Crops can be played on its own.

## For players

### What the mods add

**[CP] Carnivorous Crops** adds 13 seasonal carnivorous plants, including Venus flytraps, pitcher plants, sundews, butterworts, cobra lilies, and more. Grow them from their seeds, then harvest their plant parts. Some plants regrow after harvest, while others need to be replanted.

The **Botanical Extractor** and selected existing artisan machines turn plant harvests into 20 botanical goods. The Botanical Extractor can be crafted after reaching Farming level 4. Five of the plants also have giant crop variants.

**Insect Valley** adds 268 collectible insects, seven types of specialized bait, and two tools: the Bug Net and Iridium Bug Net. Insects depend on where and when you catch them, and bait type and insect rarity affect which insects can be caught.

The Terrarium Maker turns one insect and one Glassworks Reinforced Glass into a colored insect terrarium in one day. Terrariums sell for three times the insect's base price and receive the Artisan profession bonus. Craft the machine at Mining level 5 using 10 Glass, 5 Reinforced Glass, 5 Iron Bars, and 40 Wood.

With CJB Item Spawner installed, its item menu lists a terrarium for each insect. UI Info Suite 2 Alternative can preview terrariums in insect tooltips (subject to its known/owned-machine settings). Neither mod is required.

The Collections menu has an **Insects** page. Uncaught species appear undiscovered; after catching one, its sprite and catch count are shown. While holding a baited net, the HUD previews eligible insects and their catch chances.

**Glassworks** adds silica, sandstone, and natural glass nodes, plus Sea Glass forage on the Beach in every season. Six native machines melt, infuse, blow, sculpt, assemble, and ornament glass. Glass materials are crafting resources and don't receive the Artisan profession bonus; finished glassware and panels do. Extra Machine Config is no longer required.

| Machine | Fuel per batch | Inputs and products |
|---|---|---|
| Glass Kiln | 1 Coal | 25 Silica -> 2 Glass; 5 Sandstone -> 1 Glass; 1 Sea Glass -> 5 Glass |
| Glass Infuser | 1 Glass | Copper Ore -> Colored Glass; Quartz -> Reinforced Glass; Fire Quartz -> Iridescent Glass |
| Glassblowing Station | 1 Colored Glass | Topaz -> Amber Bottle; Aquamarine -> Azure Vase; Ruby -> Crimson Goblet; Emerald -> Emerald Bowl; Amethyst -> Amethyst Decanter; Diamond -> Opalescent Vase |
| Glassworking Station | 1 Colored Glass | Duck Feather -> Glass Songbird; Tigerseye -> Glass Butterfly; Sea Glass -> Glass Jellyfish; Fairy Rose -> Glass Flower |
| Stained Glass Maker | None | 5 Glass -> Stained Glass Panel; 5 Sea Glass -> Moonlight Panel; 5 Colored Glass -> Sunflower Panel; 5 Reinforced Glass -> Rose Panel; 5 Iridescent Glass -> Cathedral Panel |
| Ornamental Glass Forge | 1 Iridescent Glass | Approved gems -> named Glass Dragons; metal bars -> named Gilded Chalices; Prismatic Shard -> Celestial Orb |

Unless stated otherwise, each recipe consumes one input and produces one item. The forge accepts Copper, Iron, Gold, Iridium, and Radioactive Bars, but not Refined Quartz. Dragons and chalices retain their input identity and sell for `3 * input base price + 350g`, before Artisan bonuses; quality is not copied. The Celestial Orb sells for 6,350g. Blown vessels and small sculptures sell for `2 * primary input base price + 100g`; panels sell for 1.5 times the value of their five glass pieces. Butterfly Panel remains defined for existing saves but has no production recipe.

Each of the 40 dragon ingredients and five chalice bars has its own named item and precolored 16x16 sprite, derived from the original dragon/chalice artwork and the input's vanilla sprite palette. This preserves outlines, transparency, and glass/metal shading without runtime tinting or an extra framework. Only these colored dragon and chalice variants are registered, including in item browsers. Recipes, fuel, processing times, and input-scaled prices are unchanged.

The 40 dragon ingredients are Amethyst, Aquamarine, Diamond, Emerald, Jade, Ruby, Topaz; Earth Crystal, Fire Quartz, Frozen Tear, Quartz; Aerinite, Alamite, Baryte, Bixite, Calcite, Celestine, Dolomite, Esperite, Fairy Stone, Fire Opal, Fluorapatite, Geminite, Ghost Crystal, Helvite, Jagoite, Jamborite, Jasper, Kyanite, Lemon Stone, Malachite, Nekoite, Neptunite, Obsidian, Ocean Stone, Opal, Pyrite, Star Shards, Tigerseye; and Pearl. Prismatic Shard is reserved for the orb. Rock-like minerals, including Sandstone and Basalt, are excluded.

Machine crafting unlocks at Mining 3 (Kiln), 4 (Infuser), 5 (Glassworking Station, Glassblowing Station, Stained Glass Maker), and 8 (Ornamental Glass Forge). Robin also sells the four new machine recipes for existing saves. All six machines use matching shaded 16x32 sprites. Existing Kilns and Glassworking Stations retain their IDs; already-running batches can finish, but new batches use the revised recipes.

### Requirements and installation

- Stardew Valley with **SMAPI 4.0.0 or later**.
- **Content Patcher 2.0.0 or later** for `[CP] Carnivorous Crops`.
- **Item Extensions 1.15.0 or later** for Glassworks (which requires SMAPI 4.2.1 or later).
- Install `[CP] Carnivorous Crops`, `InsectValley`, and Glassworks as separate mod folders. Insect Valley requires both Carnivorous Crops and Glassworks; several bait recipes use Carnivorous Crops' plant-based goods.

Install the three mod folders separately into `Stardew Valley/Mods`:

```text
Mods/
├── [CP] Carnivorous Crops/
├── InsectValley/
└── Glassworks/
```

Do not install the source-code folders from this repository as mod folders. Use the folders from a release or the developer build output.

### Getting started

1. Plant carnivorous crop seeds in their listed growing seasons. Check seed descriptions for season and growth information.
2. Craft a Botanical Extractor (Farming level 4) and use it, along with the supported artisan machines, to process harvests into botanical goods.
3. Equip a Bug Net or Iridium Bug Net and attach bait in its single bait slot. Bait is consumed on each swing, even if no insect can be caught in the current conditions.
4. Catch insects in suitable locations, seasons, and times. If your inventory is full, a caught insect drops nearby.
5. Check the Collections menu to see which insects you have found and how many of each you have caught.

When upgrading an older installation, remove the legacy `Mods/CarnivorousPlants` folder and any old split `Mods/InsectValley` folder before installing the current two folders. Insect and bait IDs use the `InsectValley.Core` namespace; saves or other content referring to their former `CarnivorousCrops.ContentPack` IDs may need those items replaced or references updated.

## For developers

### Repository layout

- `[CP] Carnivorous Crops/` is a content-only Content Patcher pack. Its `content.json`, `data/`, and `assets/` define the crops, seeds, plant products, machine outputs, recipes, and sprites. There is no C# project for this mod.
- `[CP] Glassworks/` is a content-only Content Patcher pack. It registers custom mine resources with Item Extensions and uses native `MachineData.AdditionalConsumedItems` for machine-wide fuel. Each input has only one output rule per machine. The forge uses explicit ID triggers for its approved ingredients, avoiding changes to vanilla items' tags, and native preserved-name and price fields for its variants.
- `InsectValley.Core/` is the SMAPI C# mod. `data/` defines insect, bait, tool, and recipe data; `assets/` contains their textures. The `InsectValleyContent` class loads these definitions into the game's data assets.
- Insect definitions include custom fields for type, rarity, catch locations, seasons, times, and weight. `InsectDataCache` parses and indexes them; `InsectCatchRules` and `InsectCatchService` determine and perform catches. Harmony patches in `BugNetPatches` connect the nets to the game's tool behavior, while `InsectCollectionPatches` adds the insect collection page.
- Successful catches are stored per player in `Farmer.modData` under the `InsectValley.Core/Caught/` key prefix.
- The Terrarium Maker uses the registered `InsectValley.Core_TERRARIUM DROP_IN_ID` item query for sprite-based glass tinting, rather than an `OutputMethod` that UI Info Suite skips. Native machine fields still handle the preserved insect name and price multiplier. The query accepts any object for static previews, like vanilla's `FLAVORED_ITEM`; machine triggers restrict production to insects.
- CJB Item Spawner hard-codes vanilla flavored variants, so `TerrariumBrowserCompatibility` optionally extends its variant enumeration through Harmony. Browser entries use the same native machine output path as production, keeping names, prices, tint, and insect identity consistent. This adds no new item IDs or required dependencies and leaves existing terrariums unchanged.
- `InsectValley.Tests/` contains unit tests for data and catch rules. `InsectValley.Tests/GameAcceptanceTests/` contains a separate in-game validation mod.
- `CarnivorousCrops.Tests/` tests the Content Patcher pack's data.

### Build and test

From the repository root, rebuild and stage the mods with:

```powershell
.\build-mods.ps1
```

The script discovers SMAPI projects from their manifests, skips test projects, stages the build, and replaces this repository's current and legacy mod folders in the resolved Stardew Valley `Mods` directory. The Insect Valley build also stages the `[CP] Carnivorous Crops` pack, and the script stages `[CP] Glassworks`. Package all three mod folders separately for release.

Run the unit tests with:

```powershell
dotnet test CarnivorousCrops.Tests\CarnivorousCrops.Tests.csproj
dotnet test InsectValley.Tests\InsectValley.Tests.csproj
```

To run the in-game acceptance checks, build `InsectValley.Tests\GameAcceptanceTests\CarnivorousPlants.GameAcceptanceTests.csproj`, then copy its output DLL and `manifest.json` to a new `Mods\CarnivorousPlants.GameAcceptanceTests` folder. Launch SMAPI with Content Patcher, Carnivorous Crops, Glassworks and its dependencies, and Insect Valley enabled, then load a save. The harness checks loaded crop schedules and harvest items, artisan machine outputs, terrarium output, insect and bait data, legendary insects, and bug-net attachments. If installed, it also checks CJB variants for all 268 insects and UI Info Suite 2 Alternative's actual terrarium previews; absent optional mods are explicitly skipped. It reports `PASS` and `FAIL` entries plus a final summary in the SMAPI log; the checks are read-only.

The Insect Valley core project targets .NET 6 and uses `Pathoschild.Stardew.ModBuildConfig`. Its unit-test project targets .NET 10.
