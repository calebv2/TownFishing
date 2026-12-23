# Town Fishing

A multiplayer fishing mod for A Township Tale on PC VR. Cast with a wrist flick, watch the float dip, lift the rod to hook a fish and turn the crank to land it.

## Install 0.6.0

Use MelonLoader 0.7.3 and SyncLib 1.1.1 on the server and on each PC client. Choose one [release download](https://github.com/calebv2/TownFishing/releases/latest).

| Package | Where it goes |
| --- | --- |
| Client | Copy the contents of Mods into your game Mods folder. |
| Server | Copy the contents of Mods into your server Mods folder. |
| Combined | Use Client/Mods on each PC and Server/Mods on the server. |

Playing on Quest? Use the separate [Quest download](https://github.com/calebv2/TownFishing/releases/tag/v0.6.0-quest).

Close the game or stop the server before replacing its DLL. Install only one copy of the appropriate DLL per side. Restart and look for Town Fishing 0.6.0 in the MelonLoader log.

Keep your existing UserData/TownFishing folder when upgrading. The server creates fishing.json on first launch. The [example configuration](fishing.example.json) is for reference. Set custom fishing spots to match your map.

Finish any in-progress Trail or Deepwater crafts before upgrading. Existing rods and loose pages retain their IDs for compatibility. If you only learned an upgrade recipe, learn the standard rod page.

## On the water

![Universal fishing rod with the line threaded through the guides](docs/rod.png)

<details>
<summary>Reel and grip close-up</summary>

![Brass reel, teal bindings and cross-stitched leather grip](docs/reel.png)

</details>


- Spawn `ATT_FishingRod` or learn `ATT_FishingRecipe_Rod` at the workbench. One rod covers every water type. Craft it with two sticks, one rope clump and one small metal buckle.
- Hold Grip, squeeze Trigger and release Trigger during the forward swing. With Vive Wands, keep the trigger held and squeeze and release the side grip during the swing.
- Bait is optional. Try a brown mushroom, cave mushroom or dragonfly on the hook.
- Lift the tip when the float dives. Turn the crank counterclockwise as viewed from the knob. Ease off when the fish pulls and collect your catch from the rod tip.

See the [player and server guide](docs/Guide.txt) for recipes, controls, water regions, fishing journals and server commands. The [loot tables](docs/Loot-Tables.txt) list item IDs and weights.

## Where to fish

**For food, fish the town river. For treasure or Swiftfin, head to the forest.** The same rod works everywhere. The bobber's first contact with water determines your catch table, even when you cast from a bridge.

| Map | Where to cast | Default profile |
| --- | --- | --- |
| Stock town | Town river in the overworld | Town |
| Stock forest | Generated forest rivers | Forest |
| Forest Rewrite | Generated rivers, Forest Rewrite lake and Redwoods Hollow fishing pond | Forest |
| Other custom maps | Water marked by the server owner in `fishing.json` | The spot's `lootRegion` |

Stock rivers work without Forest Rewrite. **The Forest Rewrite lake and pond use Forest odds**, including 15% treasure. Shallows, Lake, Deep lake and Cave are optional server-defined zones. A lake's size or depth alone does not select one of those profiles.

### What you can hook

These are **0.6.0 defaults per successful hook**. Missed bites and fish that escape affect what you bring home. The trophy column applies only when you hook a fish.

| Water profile | Fish | Junk | Treasure | Trophy if fish |
| --- | ---: | ---: | ---: | ---: |
| Town | 98% | 1.75% | 0.25% | 6% |
| Forest | 75% | 10% | 15% | 14% |
| Shallows | 96% | 3.5% | 0.5% | 7% |
| Lake | 88% | 5% | 7% | 17% |
| Deep lake | 85% | 5% | 10% | 25% |
| Cave | 80% | 8% | 12% | 19% |

### Fish by location

Daytime with the universal rod and no bait. Each percentage includes the chance of hooking a fish in that water. The rest of each row is junk or treasure. Rounding can affect totals.

| Water | River Perch | Copperfin | Moon Trout | Swiftfin | Cavefin |
| --- | ---: | ---: | ---: | ---: | ---: |
| Town | 46.33% | 31.51% | 15.12% | 5.04% | 0% |
| Forest | 25.72% | 21.66% | 11.05% | 16.57% | 0% |
| Shallows | 61.08% | 27.25% | 6.39% | 1.28% | 0% |
| Lake | 30.58% | 21.17% | 29.86% | 6.40% | 0% |
| Deep lake | 18.01% | 18.01% | 39.19% | 9.80% | 0% |
| Cave | 11.71% | 20.50% | 11.95% | 7.96% | 27.88% |

- **Moon Trout** get a night bonus. In a designated Deep lake zone their chance rises from 39.19% to 53.64%.
- **Lava** in the nether of the Cinderdeep mod can be fished with the same rod. It has its own odds and settings file; see the [guide](docs/Guide.txt).
- **Cavefin** appear only in designated Cave zones by default. A stock map without configured spots still offers the other four species.
- **Forest treasure** favors Gotera materials, walnut and redwood seeds, and select Hebios parts. All regions can yield ingots, leather rolls, coins and salvage.

[Full fishing guide, night and bait odds](docs/Fishing.md) · [All 126 loot items by water and percentage](docs/Catch-Rates.md)

## Fish and food

Raw and cooked fish each yield eight pieces when sliced. Cooked fish provide more food and stronger bonuses.

| Species | Benefit |
| --- | --- |
| River Perch | Food |
| Copperfin | Attack damage |
| Moon Trout | Nourishment over time |
| Swiftfin | Movement speed |
| Cavefin | Extra food |

The previews follow the table from top to bottom. Sashimi appears on the left of the second image and cooked pieces on the right.

<img src="docs/fish.png" width="39%" alt="Whole fish"> <img src="docs/slices.png" width="50%" alt="Raw and cooked slices">

## Asset ownership

The custom models, textures and other original art in this mod were made by calebv2 and are the property of calebv2, who also uses them in their own game. All rights reserved. You may install and play the mod, but you may not extract, reuse, republish or sell the assets without written permission. See [ASSETS.md](ASSETS.md).

## Build from source

Use Windows PowerShell and the Unity 2020.3.23f1 editor toolchain. Copy the matching ATT managed assemblies, including the Unity, SteamVR, framework and game dependencies, into a local References directory alongside Build.ps1. Include MelonLoader.dll and SyncLib.dll from your installation. Keep one copy of each assembly. The client embeds the supplied TownFishing.Visuals asset bundle.

```powershell
.\Build.ps1 -References .\References
.\Tests\Run.ps1
```

Both scripts accept -Editor with the path to the Unity Editor directory. Build.ps1 writes both DLLs to bin. The standalone tests cover fishing sessions, catch holding, casting and wand input.
