"""The keys that work on a chest you look at and its group, and auto deposit.

    devharness --profile Dev check game-checks/groups.py --use bin/Release/BetterChests.dll
"""

import math
import time

MODS = ["BetterChests"]

# Flat, open ground in the test world.
SITE = (-283, 283)
LEFTOVERS = ("piece_chest_wood", "Wood", "Stone", "Resin")
CHEST = "piece_chest_wood"


def before_each(game):
    """Start at noon on open ground, unnoticed, with empty bags and two empty chests side by side."""
    game.console("tod 0.5")
    game.console("env Clear")
    game.cheat("god", True)
    game.cheat("ghost", True)
    if not game.state()["takesInput"]:
        game.press("Escape")
    game.wait_until(lambda: game.state()["takesInput"], "the windows to close")
    if math.dist(game.state()["position"][::2], SITE) > 50:
        game.console(f"goto {SITE[0]} {SITE[1]}")
        game.wait_until(lambda: arrived(game), "the character to arrive", timeout=60)
        # The ground takes a moment to load around it.
        time.sleep(5)
    for prefab in LEFTOVERS:
        for left in game.find(prefab, radius=60):
            game.remove(left)
    game.move([SITE[0], 600, SITE[1]])
    game.expect(not carried(game), f"the bags to be empty; there's {carried(game)}")
    x, y, z = game.state()["position"]
    for side in (-1, 1):
        game.spawn(CHEST, position=[x + 3, y + 0.1, z + side])
    time.sleep(0.5)


def arrived(game):
    """Whether the character is standing still at the site, after the teleport."""
    before = game.state()["position"]
    time.sleep(0.5)
    after = game.state()["position"]
    return math.dist(after[::2], SITE) < 5 and math.dist(before, after) < 0.01 and after[1] > 31


def carried(game):
    """How much of each material is in the inventory."""
    amounts = {}
    for item in game.state()["inventory"]:
        if item["prefab"] in LEFTOVERS:
            amounts[item["prefab"]] = amounts.get(item["prefab"], 0) + item["count"]
    return amounts


def chests(game):
    """Both chests, always in the same order."""
    return sorted(game.find(CHEST), key=lambda chest: chest["position"][2])


def use(game, chest, keys, message):
    """Look at a chest without opening it, press a key and wait for what it says."""
    game.stand_by(chest)
    since = game.now()
    game.press(keys)
    game.wait_for_message(message, since)
    game.expect(game.state()["takesInput"], "the chest to stay closed")


def check_deposit_all_and_take_all(game):
    """F puts everything in the chest, and T takes it all back."""
    game.give("Wood", count=30)
    game.give("Stone", count=20)
    first, _ = chests(game)
    use(game, first, "F", "Deposited")
    game.expect(not carried(game), f"nothing to be left in the bags; there's {carried(game)}")
    use(game, first, "T", "Took")
    game.expect(carried(game) == {"Wood": 30, "Stone": 20}, f"everything to be back; there's {carried(game)}")
    empty(game, first)


def check_place_stacks(game):
    """G only puts what the chest already holds."""
    first, _ = chests(game)
    game.give("Wood", count=10)
    use(game, first, "F", "Deposited")
    game.give("Wood", count=5)
    game.give("Stone", count=5)
    use(game, first, "G", "Placed")
    game.expect(carried(game) == {"Stone": 5}, f"only the stone to be left; there's {carried(game)}")
    empty(game, first)


def check_restock_from_the_group(game):
    """R at one chest tops up a stack from the other chest of the group."""
    first, second = chests(game)
    game.give("Wood", count=40)
    use(game, second, "F", "Deposited")
    game.give("Wood", count=20)
    use(game, first, "R", "Restocked")
    game.expect(carried(game) == {"Wood": 50}, f"a full stack of wood; there's {carried(game)}")
    empty(game, first)


def check_sort_group(game):
    """Shift+H gathers the wood of both chests, so that taking it all from one chest gets it all."""
    first, second = chests(game)
    for chest in (first, second):
        game.give("Wood", count=10)
        game.give("Stone", count=10)
        use(game, chest, "F", "Deposited")
    use(game, first, "Shift+H", "Sorted 2 chests")
    use(game, first, "T", "Took")
    game.expect(sorted(carried(game).values()) == [20], f"20 of one material in a chest; there's {carried(game)}")
    empty(game, first)


def check_auto_deposit(game):
    """Dropping an item next to the chests stores it in the one that has the same."""
    first, second = chests(game)
    game.give("Wood", count=10)
    use(game, second, "F", "Deposited")
    game.give("Wood", count=7)
    game.stand_by(first)
    # Only chests in the direction the character faces count, and it turns to where it walks.
    game.press("W", seconds=0.3)
    drop(game, "Wood")
    game.wait_until(lambda: not carried(game) and not game.find("Wood"), "the dropped wood to be stored")
    use(game, second, "T", "Took")
    game.expect(carried(game) == {"Wood": 17}, f"all wood to be in the second chest; there's {carried(game)}")
    empty(game, second)


def drop(game, prefab):
    """Drop a stack with Ctrl and a click in the inventory."""
    game.press("Tab")
    game.wait_until(lambda: not game.state()["takesInput"], "the inventory to open")
    time.sleep(0.5)
    column, row = next(item["slot"] for item in game.state()["inventory"] if item["prefab"] == prefab)
    slots = [control["at"] for control in game.windows()["controls"] if "/PlayerGrid/" in control["path"]]
    slots.sort(key=lambda at: (round(at[1] / 10), at[0]))
    at = slots[row * 8 + column]
    with game.controls.held("Ctrl"):
        time.sleep(0.1)
        game.controls.click(at=(at[0], at[1]))
        time.sleep(0.1)
    game.press("Tab")
    game.wait_until(lambda: game.state()["takesInput"], "the inventory to close")


def empty(game, chest):
    """Put everything in a chest and take the chests away, so the next check starts with empty bags."""
    if carried(game):
        use(game, chest, "F", "Deposited")
