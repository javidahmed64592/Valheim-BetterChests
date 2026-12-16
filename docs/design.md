# Better Chests: Design

What the mod is meant to be, how its parts fit together, and what was decided on the way. How each part works in detail is in the comments of its class.

## Aim

Chests that stand together work as one. Putting things away, finding them and taking what you need should take one key, without remembering which chest holds what.

## How It Works

1. **Groups** (`ChestClusters`): a chest belongs to a group when it's within a metre of any chest in it. Every feature works on groups, and only on chests the player could open.
2. **Asking for a chest** (`ChestRequests`): only a chest's owner may change it, so every feature asks for it first, as opening it does. The "yes" arrives before the chest itself, so a request waits until this game owns the chest and then loads its contents. Chests that someone has open are skipped.
3. **The chest panel** (`UI/`): title and search in one row, five buttons under it, and the grid made to fit.
4. **Search** (`Search/`) shows copies of matching items from the whole group in the open chest's grid. A click acts on the real item in its real chest, never on the copy.
5. **Keys** (`Keys/`) do the same as the buttons, also while only looking at a chest. The key is then cancelled for the game and for other mods, so `F` doesn't also use the Forsaken power.
6. **Sorting** (`Sorting/`): `ItemCategories` has the order of the groups. `ItemTiers` works out the biome an item comes from with the game's own data, so items from updates and other mods sort sensibly too.

## Saved Data

| Where | What |
|---|---|
| An item, `BetterChests_Keep` | Marked to keep. It moves along with the item and does nothing without the mod. |

Chests hold ordinary items, so the mod isn't required (`NotEnforced`).

## Decisions

- **Deposit all and Place stacks never take the hotbar, equipped items or items marked to keep.**
- **Auto deposit leaves the item on the ground for a few seconds**, so that anyone can still pick it up. It only uses a chest the player threw it towards.
- **Deposits go to chests that already hold the item first**, then to any chest with room.
- **Duplicates are shown, not moved.** A blue frame and a glow point them out; gathering them is the player's choice.
- **While searching, the buttons work on the whole group.** Otherwise they work on the open chest, apart from Restock, which always uses the group.
- **Sorting a group gives each item a chest of its own** where there are enough. Big stocks get whole chests, and an item is only split when nothing else fits.
- **Upgrade materials** are green when you carry enough, amber when the chests make up the rest, and red when there isn't enough. The glow for duplicates wins over the glow for materials.
- **The key order follows the buttons:** `R`, `T`, `F`, `G`, `H`.
- **Marking items to keep is core**, as Deposit all depends on it. Search, auto deposit, tooltips, key hints and the split controls can turn off on their own, and a hint disappears together with its feature.

## Good to Know

- `betterchests_sortinfo` in the console writes every item's place in the order to the log.
- Other mods that sort or stack chests do the same things. The README names the overlap.
