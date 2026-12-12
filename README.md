# Town Fishing

A multiplayer fishing mod for A Township Tale on PC VR. Cast with a wrist flick, watch the float dip, lift the rod to hook a fish and turn the crank to land it.

## Install 0.5.1

Use MelonLoader 0.7.3 and SyncLib 1.1.1 on the server and on each PC client. Choose one [release download](https://github.com/calebv2/TownFishing/releases/latest).

| Package | Where it goes |
| --- | --- |
| Client | Copy the contents of Mods into your game Mods folder. |
| Server | Copy the contents of Mods into your server Mods folder. |
| Combined | Use Client/Mods on each PC and Server/Mods on the server. |

Close the game or stop the server before replacing its DLL. Install only one copy of the appropriate DLL per side. Restart and look for Town Fishing 0.5.1 in the MelonLoader log.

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

## Build from source

Use Windows PowerShell and the Unity 2020.3.23f1 editor toolchain. Copy the matching ATT managed assemblies, including the Unity, SteamVR, framework and game dependencies, into a local References directory alongside Build.ps1. Include MelonLoader.dll and SyncLib.dll from your installation. Keep one copy of each assembly. The client embeds the supplied TownFishing.Visuals asset bundle.

```powershell
.\Build.ps1 -References .\References
.\Tests\Run.ps1
```

Both scripts accept -Editor with the path to the Unity Editor directory. Build.ps1 writes both DLLs to bin. The standalone tests cover fishing sessions, catch holding, casting and wand input.
