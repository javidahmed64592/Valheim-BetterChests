using System.Collections.Generic;
using System.Linq;

using BetterChests.Deposit;
using BetterChests.Sorting;

using Xunit;

using ItemType = ItemDrop.ItemData.ItemType;

namespace BetterChests.Tests;

/// <summary>Outside the game there are no recipes or biomes to read, so items without a fixed place have no tier.</summary>
public class SortingTests
{
    [Fact]
    public void WeaponsGoByClassThenHandsAndComeBeforeShieldsAndArmour()
    {
        List<ItemDrop.ItemData> items =
        [
            Item("chest", ItemType.Chest),
            Item("shield", ItemType.Shield),
            Item("bow", ItemType.Bow, Skills.SkillType.Bows),
            Item("pickaxe", ItemType.TwoHandedWeapon, Skills.SkillType.Pickaxes),
            Item("greatsword", ItemType.TwoHandedWeapon, Skills.SkillType.Swords),
            Item("axe", ItemType.OneHandedWeapon, Skills.SkillType.Axes),
            Item("sword", ItemType.OneHandedWeapon, Skills.SkillType.Swords),
            Item("arrow", ItemType.Ammo),
        ];

        Assert.Equal(["arrow", "sword", "greatsword", "axe", "bow", "shield", "pickaxe", "chest"], Sorted(items));
    }

    [Fact]
    public void FoodGoesByTheStatItRaisesMostThenHowMuch()
    {
        List<ItemDrop.ItemData> items =
        [
            Food("eitr", 20f, 20f, 70f),
            Food("stamina", 20f, 60f, 0f),
            Food("balanced", 50f, 48f, 0f),
            Food("big health", 70f, 20f, 0f),
            Food("small health", 40f, 10f, 0f),
        ];

        Assert.Equal(["small health", "big health", "balanced", "stamina", "eitr"], Sorted(items));
    }

    [Fact]
    public void UpgradeKitsGoByKindThenTier()
    {
        List<ItemDrop.ItemData> items =
        [
            Item("$item_upgrader_tier1 $item_upgrader_weapon", ItemType.Material),
            Item("$item_upgrader_tier10 $item_upgrader_armor", ItemType.Material),
            Item("$item_upgrader_tier2 $item_upgrader_armor", ItemType.Material),
        ];

        Assert.Equal([items[2], items[1], items[0]], items.OrderBy(ItemCategories.KeyOf));
    }

    [Theory]
    [InlineData("$item_chest_mage_deepnorth", "", "deepnorth mage")]
    [InlineData("$item_cape_deepnorth_mage", "", "deepnorth mage")]
    [InlineData("$item_helmet_bronze", "bronze set", "bronze set")]
    [InlineData("", "", "armorironchest")]
    public void ArmourPiecesOfOneSetShareAFamily(string name, string set, string expected)
    {
        ItemDrop.ItemData.SharedData shared = new() { m_name = name, m_setName = set, m_itemType = ItemType.Chest };

        Assert.Equal(expected, ItemCategories.ArmourFamily(shared, "ArmorIronChest"));
        shared.m_itemType = ItemType.Shield;
        Assert.Null(ItemCategories.ArmourFamily(shared, "ArmorIronChest"));
    }

    [Fact]
    public void MergingFillsStacksWithoutLosingItems()
    {
        List<ItemDrop.ItemData> items = [Stack("wood", 30), Stack("stone", 10), Stack("wood", 40), Stack("wood", 5), Stack("stone", 1)];
        items[3].m_cheated = true;

        ChestSort.MergeStacks(items);

        Assert.Equal([("wood", 50), ("stone", 11), ("wood", 25)], items.Select(item => (item.m_shared.m_name, item.m_stack)));
        Assert.Equal([false, false, true], items.Select(item => item.m_cheated));
    }

    [Fact]
    public void MergingKeepsQualitiesOfAnUpgradableItemApart()
    {
        List<ItemDrop.ItemData> items = [Stack("bomb", 10), Stack("bomb", 10)];
        items.ForEach(item => item.m_shared.m_maxQuality = 4);
        items[1].m_quality = 2;

        ChestSort.MergeStacks(items);

        Assert.Equal([10, 10], items.Select(item => item.m_stack));
    }

    [Fact]
    public void TheHotbarAndWornItemsAreAlwaysKept()
    {
        ItemDrop.ItemData item = Stack("wood", 1);
        item.m_gridPos = new Vector2i(3, 1);
        Assert.False(KeepItems.AlwaysKept(item));
        Assert.False(KeepItems.IsMarked(item));

        item.m_equipped = true;
        Assert.True(KeepItems.AlwaysKept(item));

        item.m_equipped = false;
        item.m_gridPos = new Vector2i(3, 0);
        Assert.True(KeepItems.AlwaysKept(item));

        item.m_customData["BetterChests_Keep"] = "1";
        Assert.True(KeepItems.IsMarked(item));
    }

    private static IEnumerable<string> Sorted(IEnumerable<ItemDrop.ItemData> items)
    {
        return items.OrderBy(ItemCategories.KeyOf).Select(item => item.m_shared.m_name);
    }

    private static ItemDrop.ItemData Item(string name, ItemType type, Skills.SkillType skill = Skills.SkillType.None)
    {
        return new ItemDrop.ItemData { m_shared = new ItemDrop.ItemData.SharedData { m_name = name, m_itemType = type, m_skillType = skill } };
    }

    private static ItemDrop.ItemData Food(string name, float health, float stamina, float eitr)
    {
        ItemDrop.ItemData item = Item(name, ItemType.Consumable);
        (item.m_shared.m_food, item.m_shared.m_foodStamina, item.m_shared.m_foodEitr) = (health, stamina, eitr);
        return item;
    }

    private static ItemDrop.ItemData Stack(string name, int count)
    {
        ItemDrop.ItemData item = Item(name, ItemType.Material);
        item.m_shared.m_maxStackSize = 50;
        item.m_stack = count;
        return item;
    }
}
