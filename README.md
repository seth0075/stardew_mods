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
| Glassblowing Station | 1 Glass | Topaz -> Amber Bottle; Aquamarine -> Azure Vase; Ruby -> Crimson Goblet; Emerald -> Emerald Bowl; Amethyst -> Amethyst Decanter; Diamond -> Opalescent Vase |
| Glassworking Station | 1 Colored Glass | Duck Feather -> Glass Songbird; Tigerseye -> Glass Butterfly; Sea Glass -> Glass Jellyfish; Fairy Rose -> Glass Flower |
| Stained Glass Maker | 1 Colored Glass | Approved gems -> named Stained Glass (480 minutes) |
| Ornamental Glass Forge | 1 Iridescent Glass | Gem-flavored Stained Glass -> matching Glass Dragons; metal bars -> named Gilded Chalices; Prismatic Shard -> Celestial Orb |

Unless stated otherwise, each recipe consumes one input and produces one item. The forge accepts Copper, Iron, Gold, Iridium, and Radioactive Bars, but not Refined Quartz. Dragons retain the stained glass's original gem name and color and sell for `3 * stained glass base price + 350g`; chalices sell for `3 * bar base price + 350g`, before Artisan bonuses. Quality is not copied. Stained Glass sells for `2 * gem base price + 100g`. Raw gems no longer make dragons directly. The Celestial Orb sells for 6,350g. Blown vessels and small sculptures sell for `2 * primary input base price + 100g`.

Dragons, chalices, and stained glass each share one item ID per product, so shipping any one of each completes their shipping entries. DISCO selects precolored 16x16 sprites based on the preserved input; the distinct artwork, input names, prices, and non-stacking variants remain intact. The old stained-glass panel items and their recipes have been removed; existing old panels will no longer resolve after updating.

Glassworks lists individual dragon, chalice, and stained-glass variants in Lookup Anything and CJB Item Spawner when those optional browsers are installed.

The 40 stained-glass ingredients (and resulting dragon variants) are Amethyst, Aquamarine, Diamond, Emerald, Jade, Ruby, Topaz; Earth Crystal, Fire Quartz, Frozen Tear, Quartz; Aerinite, Alamite, Baryte, Bixite, Calcite, Celestine, Dolomite, Esperite, Fairy Stone, Fire Opal, Fluorapatite, Geminite, Ghost Crystal, Helvite, Jagoite, Jamborite, Jasper, Kyanite, Lemon Stone, Malachite, Nekoite, Neptunite, Obsidian, Ocean Stone, Opal, Pyrite, Star Shards, Tigerseye; and Pearl. Prismatic Shard is reserved for the orb. Rock-like minerals, including Sandstone and Basalt, are excluded.

Machine crafting unlocks at Mining 3 (Kiln), 4 (Infuser), 5 (Glassworking Station, Glassblowing Station, Stained Glass Maker), and 8 (Ornamental Glass Forge). Robin also sells the four new machine recipes for existing saves. All six machines use matching shaded 16x32 sprites. Existing Kilns and Glassworking Stations retain their IDs; already-running batches can finish, but new batches use the revised recipes.

### Requirements and installation

- Stardew Valley with **SMAPI 4.0.0 or later**.
- **Content Patcher 2.0.0 or later** for `[CP] Carnivorous Crops`.
- **Item Extensions 1.15.0 or later** for Glassworks (which requires SMAPI 4.2.1 or later).
- **DISCO 1.1.1 or later** for Glassworks' input-specific ornament sprites (requires SMAPI 4.4.0 and Stardew Valley 1.6.15 or later).
- Install `[CP] Carnivorous Crops`, `InsectValley`, and `Glassworks.Core` as separate mod folders. Insect Valley requires both Carnivorous Crops and Glassworks; several bait recipes use Carnivorous Crops' plant-based goods. Neither item browser is required.

Install the mod folders separately into `Stardew Valley/Mods`:

```text
Mods/
├── [CP] Carnivorous Crops/
├── InsectValley/
└── Glassworks.Core/
```

Do not install the source-code folders from this repository as mod folders. Use the folders from a release or the developer build output.

### Getting started

1. Plant carnivorous crop seeds in their listed growing seasons. Check seed descriptions for season and growth information.
2. Craft a Botanical Extractor (Farming level 4) and use it, along with the supported artisan machines, to process harvests into botanical goods.
3. Equip a Bug Net or Iridium Bug Net and attach bait in its single bait slot. Bait is consumed on each swing, even if no insect can be caught in the current conditions.
4. Catch insects in suitable locations, seasons, and times. If your inventory is full, a caught insect drops nearby.
5. Check the Collections menu to see which insects you have found and how many of each you have caught.

When upgrading an older installation, remove the legacy `Mods/CarnivorousPlants` folder and any old split `Mods/InsectValley` folder before installing the current two folders. Insect and bait IDs use the `InsectValley.Core` namespace; saves or other content referring to their former `CarnivorousCrops.ContentPack` IDs may need those items replaced or references updated.

When upgrading Glassworks, remove the old `Mods/Glassworks`, `Mods/[CP] Glassworks`, and standalone `Mods/Glassworks.Core` folders before installing the new `Glassworks.Core` folder. The mod ID and existing item IDs are unchanged.

## For developers

### Repository layout

- `[CP] Carnivorous Crops/` is a content-only Content Patcher pack. Its `content.json`, `data/`, and `assets/` define the crops, seeds, plant products, machine outputs, recipes, and sprites. There is no C# project for this mod.
- `Glassworks.Core/` contains the complete Glassworks SMAPI mod, including its `data/` and `assets/`. It registers the data and textures, including Item Extensions resources and DISCO sprite rules, and adds variants to supported browsers without changing shared shipping IDs. It retains the `Glassworks.ContentPack` item namespace for save compatibility. Its machines use native `MachineData.AdditionalConsumedItems` for machine-wide fuel.
- `InsectValley.Core/` is the SMAPI C# mod. `data/` defines insect, bait, tool, and recipe data; `assets/` contains their textures. The `InsectValleyContent` class loads these definitions into the game's data assets.
- Insect definitions include custom fields for type, rarity, catch locations, seasons, times, and weight. `InsectDataCache` parses and indexes them; `InsectCatchRules` and `InsectCatchService` determine and perform catches. Harmony patches in `BugNetPatches` connect the nets to the game's tool behavior, while `InsectCollectionPatches` adds the insect collection page.
- Successful catches are stored per player in `Farmer.modData` under the `InsectValley.Core/Caught/` key prefix.
- The Terrarium Maker uses the registered `InsectValley.Core_TERRARIUM DROP_IN_ID` item query for sprite-based glass tinting, rather than an `OutputMethod` that UI Info Suite skips. Native machine fields still handle the preserved insect name and price multiplier. The query accepts any object for static previews, like vanilla's `FLAVORED_ITEM`; machine triggers restrict production to insects.
- CJB Item Spawner hard-codes vanilla flavored variants, so `TerrariumBrowserCompatibility` optionally extends its variant enumeration through Harmony. Browser entries use the same native machine output path as production, keeping names, prices, tint, and insect identity consistent. This adds no new item IDs or required dependencies and leaves existing terrariums unchanged.
- Both browser integrations use non-generic Harmony entry points with typed delegates internally, so Harmony can rebuild their shared CJB patch chain without losing generic type arguments.
- `InsectValley.Tests/` contains unit tests for data and catch rules. `InsectValley.Tests/GameAcceptanceTests/` contains a separate in-game validation mod.
- `CarnivorousCrops.Tests/` tests the Content Patcher pack's data.
- `Glassworks.Tests/` tests Glassworks machine recipes, product data, and sprite mappings.
- `Glassworks.Tests/BrowserCompatibilityTests/` is a standalone .NET 6 integration test that checks both mods' Harmony patches together against installed browser assemblies, in both registration orders.

### Build and test

From the repository root, rebuild and stage the mods with:

```powershell
.\build-mods.ps1
```

The script discovers SMAPI projects from their manifests, skips test projects, stages the build, and replaces this repository's current and legacy mod folders in the resolved Stardew Valley `Mods` directory. The Insect Valley build also stages the `[CP] Carnivorous Crops` pack; the Glassworks build includes its data and sprites in `Glassworks.Core`. Package the three mod folders separately for release.

Run the unit tests with:

```powershell
dotnet test CarnivorousCrops.Tests\CarnivorousCrops.Tests.csproj
dotnet test InsectValley.Tests\InsectValley.Tests.csproj
dotnet test Glassworks.Tests\Glassworks.Tests.csproj
```

With the .NET 6 runtime, CJB Item Spawner, and Lookup Anything installed, run the browser patch regression test (adjust the game and mods paths as needed):

```powershell
dotnet run --project Glassworks.Tests\BrowserCompatibilityTests\Glassworks.BrowserCompatibilityTests.csproj -- "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley" "$env:APPDATA\Stardrop\Data\Selected Mods"
```

To run the in-game acceptance checks, build `InsectValley.Tests\GameAcceptanceTests\CarnivorousPlants.GameAcceptanceTests.csproj`, then copy its output DLL and `manifest.json` to a new `Mods\CarnivorousPlants.GameAcceptanceTests` folder. Launch SMAPI with Content Patcher, Carnivorous Crops, Glassworks and its dependencies, and Insect Valley enabled, then load a save. The harness checks loaded crop schedules and harvest items, artisan machine outputs, terrarium output, insect and bait data, legendary insects, and bug-net attachments. If installed, it also checks CJB variants for all 268 insects, both browsers' Glassworks variants, and UI Info Suite 2 Alternative's actual terrarium previews; absent optional mods are explicitly skipped. It reports `PASS` and `FAIL` entries plus a final summary in the SMAPI log; the checks are read-only.

The Insect Valley core project targets .NET 6 and uses `Pathoschild.Stardew.ModBuildConfig`. Its unit-test project targets .NET 10.
