# Where to fish in Town Fishing 0.6.0

[Back to the README](../README.md) | [All item percentages](Catch-Rates.md) | [Controls and crafting](Guide.txt)

## Stock map

**Town river.** Cast into the river around town for reliable food. With the default settings, 98 out of 100 hooks on average are fish. Town is a good place to get Copperfin for the attack bonus.

**Stock forest rivers.** Follow a generated river into the forest and cast onto its surface. No extra map mod or coordinates are required. Treasure has a 15% chance here, compared with 0.25% in town. Swiftfin also appear more often here than in any other default profile.

## Forest Rewrite and other custom forests

**Forest Rewrite** adds two recognized fishing sites, the lake and the fishing pond in Redwoods Hollow. Both use the same Forest table as stock forest rivers. You can fish either for the same fish, treasure and trophy odds. For example, a Redwood Gotera Core has about a 0.614% chance per unbaited hook at all three.

**Other custom forests** can use the generated river system. For a custom pond or other water surface outside the recognized areas, the server owner must define a spot. Decorative water alone is insufficient. The mod uses the bobber's first water contact, so you can stand on shore or cast from a height.

## Catch categories

| Water profile | Fish | Junk | Treasure | Trophy if fish |
| --- | ---: | ---: | ---: | ---: |
| Town | 98% | 1.75% | 0.25% | 6% |
| Forest | 75% | 10% | 15% | 14% |
| Shallows | 96% | 3.5% | 0.5% | 7% |
| Lake | 88% | 5% | 7% | 17% |
| Deep lake | 85% | 5% | 10% | 25% |
| Cave | 80% | 8% | 12% | 19% |

The first three percentages describe all hooked rewards. The trophy chance applies within the fish category. In Forest water, 75% fish multiplied by 14% trophy gives a **10.5% chance of hooking a trophy fish**. Size affects the fight and journal record. The landed item keeps its standard size.

## Fish odds per hook

These tables include the universal rod's built-in bonus. Each row adds up to the fish chance for that water, subject to rounding. A flat 0% means the species is absent under these defaults. Bait is optional.

### Day, no bait

| Water | River Perch | Copperfin | Moon Trout | Swiftfin | Cavefin |
| --- | ---: | ---: | ---: | ---: | ---: |
| Town | 46.33% | 31.51% | 15.12% | 5.04% | 0% |
| Forest | 25.72% | 21.66% | 11.05% | 16.57% | 0% |
| Shallows | 61.08% | 27.25% | 6.39% | 1.28% | 0% |
| Lake | 30.58% | 21.17% | 29.86% | 6.40% | 0% |
| Deep lake | 18.01% | 18.01% | 39.19% | 9.80% | 0% |
| Cave | 11.71% | 20.50% | 11.95% | 7.96% | 27.88% |

### Night, no bait

| Water | River Perch | Copperfin | Moon Trout | Swiftfin | Cavefin |
| --- | ---: | ---: | ---: | ---: | ---: |
| Town | 40.14% | 27.29% | 26.20% | 4.37% | 0% |
| Forest | 22.42% | 18.88% | 19.26% | 14.44% | 0% |
| Shallows | 57.27% | 25.55% | 11.98% | 1.20% | 0% |
| Lake | 22.83% | 15.81% | 44.59% | 4.78% | 0% |
| Deep lake | 12.33% | 12.33% | 53.64% | 6.71% | 0% |
| Cave | 10.19% | 17.83% | 20.79% | 6.93% | 24.25% |

The game checks night when the float lands. At night Moon Trout get twice their daytime **weight**. The game then divides each species' weight by the new total, so the final percentage increases by less than double. Time of day leaves the fish, junk and treasure category chances unchanged.

## Bait

Bait increases the relative weights of Moon Trout, Swiftfin and Cavefin wherever they already occur. It also increases the chance that treasure comes in a salvage pouch. It does not raise the overall treasure percentage.

**Example in Forest water, daytime.** Fish columns are per hook. The pouch column is the share of treasure rolls that produce a pouch.

| Bait | Moon Trout | Swiftfin | Pouch if treasure |
| --- | ---: | ---: | ---: |
| None | 11.05% | 16.57% | 32.70% |
| Brown mushroom | 12.25% | 18.37% | 34.58% |
| Cave mushroom | 12.90% | 19.35% | 35.70% |
| Dragonfly | 13.70% | 20.54% | 37.20% |

Attach bait to the line below the tip before casting, or hold it in your free hand. The two methods do not stack. See [bait and rod controls](Guide.txt).

## Treasure by region

Every region can draw from the shared treasure list, including ten ingot types, both sizes of leather roll, tree seeds, coins and crafting supplies. The regional lists give these items extra chances.

| Water | Extra regional picks |
| --- | --- |
| Town and Shallows | No additional regional picks |
| Forest | Redwood Gotera Core, Gotera Seedling Orb, Hebios Handle Kunai, Hebios Guard, walnut and redwood seeds |
| Lake | Wooden dice, gourd canteen, medium square cloth, birch seed |
| Deep lake | Blue crystal gem, silver ore, gold ore, wooden dice |
| Cave | Blue crystal shard and gem, tier 1 geode, copper, iron, silver and mythril ore |

**How treasure splits without bait.** These numbers are percentages of treasure rolls, rounded independently. A pouch is a stack of one item, such as four flint or eight coins.

| Profile | Salvage pouch | Regional pick | Shared pick |
| --- | ---: | ---: | ---: |
| Town | 10.900% | 0% | 89.100% |
| Forest | 32.700% | 23.555% | 43.745% |
| LakeShallows | 10.900% | 0% | 89.100% |
| Lake | 35.970% | 22.410% | 41.619% |
| DeepLake | 35.970% | 22.410% | 41.619% |
| Cave | 35.970% | 22.410% | 41.619% |

The server checks an eligible rotating rare find first. This feature is off by default. It then checks for a pouch, tries the regional list if available, and rolls shared treasure otherwise. For example, the 35% Forest regional check applies only after the 32.7% pouch check misses. That gives 23.555% of Forest treasure rolls to regional picks.

[Look up any item by name and water](Catch-Rates.md) or [check the raw weights and bundle sizes](Loot-Tables.txt).

## For server owners

Edit `UserData/TownFishing/fishing.json`. The [example configuration](../fishing.example.json) starts with an empty `spots` array. The stock town river is detected in the overworld. Keep `useGeneratedRivers` enabled for generated forest rivers and the two Forest Rewrite sites.

To mark custom water, add an entry to `spots`. This example uses illustrative coordinates. Replace them with your map's water surface position and a radius of 0.5 to 100 metres that stays inside the shoreline.

```json
{
  "name": "Lower cavern pool",
  "x": 120,
  "y": 8,
  "z": -45,
  "radius": 6,
  "lootRegion": "Cave"
}
```

- Valid region names are `Town`, `Forest`, `LakeShallows`, `Lake`, `DeepLake` and `Cave`. Omitting `lootRegion` selects Town.
- At equal surface contact, a configured spot takes priority over automatic detection. The smallest matching circle wins among overlapping spots at the same height. This lets you put a DeepLake centre inside a Lake zone.
- Edit `townLoot` and `forestLoot` for their category odds. Other profiles use `regions` and their `odds` entries. A spot's `fishWeights` overrides the region's weights. A global zero disables that species everywhere.
- For the published numbers, the rod adds 0.36 power before bait. Multiply the three rarer fish weights by 1 plus total power and double Moon Trout's weight at night. Divide each by the total adjusted weight and multiply by the region's fish chance. For pouches, multiply the configured percentage by 1 plus a quarter of total power.
- Check the server log for `FISHING_CONFIG_READY` and start a new cast after edits. Custom settings can change all of these odds.

[Water detection](../Server/TownFishing/FishingWater.cs) | [Forest Rewrite sites](../Common/FishingForestPond.cs) | [Loot selection](../Server/TownFishing/FishingConfig.cs) | [Default tables](../Server/TownFishing/FishingLootCatalog.cs)
