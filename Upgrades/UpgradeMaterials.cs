using System.Collections.Generic;
using System.Globalization;
using System.Text;

using BepInEx.Configuration;

namespace BetterChests.Upgrades;

/// <summary>
/// <para>
/// For an item that can still be upgraded with a recipe the player knows: its tooltip lists what the next quality
/// level takes and where it's crafted, with how much of each material the player carries and how much the nearby
/// chests hold. The chests holding a material the player doesn't carry enough of glow, so they know where to go
/// before heading to the workbench.
/// </para>
/// <para>
/// The chests are the ones <see cref="Duplicates.ChestDuplicates"/> works out: the open chest's group and every
/// group within auto deposit range.
/// </para>
/// </summary>
internal static class UpgradeMaterials
{
    private const string HeaderColour = "#FFB75E";
    private const string EnoughColour = "#8CE08C";
    private const string InChestsColour = "#FFB75E";
    private const string MissingColour = "#FF8060";

    private static ConfigEntry<bool> _enabled;

    /// <summary>
    /// One material for the next upgrade.
    /// </summary>
    private readonly struct Material(string name, int need)
    {
        public readonly string Name = name;
        public readonly int Need = need;
    }

    private static readonly List<Material> Materials = [];

    public static bool Enabled => _enabled.Value;

    public static void BindConfig(ConfigFile config)
    {
        _enabled = config.Bind("Chest Panel", "Show Upgrade Materials", true,
            "For an item that can be upgraded, lists what the next level takes in its tooltip, with how much you carry " +
            "and how much nearby chests hold, and makes the chests holding what you're short of glow.");
    }

    /// <summary>
    /// The tooltip lines for the item's next upgrade, starting with a blank line, or "" when it can't be upgraded.
    /// </summary>
    public static string TooltipText(ItemDrop.ItemData item, List<Container> chests)
    {
        Player player = Player.m_localPlayer;
        if (!Enabled || player == null || !NextUpgrade(player, item, out Recipe recipe, out int quality))
        {
            return "";
        }

        Localization localization = Localization.instance;
        StringBuilder text = new();
        CraftingStation station = recipe.GetRequiredStation(quality);
        string header = station != null
            ? localization.Localize("$betterchests_upgrade_at", Number(quality), localization.Localize(station.m_name),
                Number(recipe.GetRequiredStationLevel(quality)))
            : localization.Localize("$betterchests_upgrade", Number(quality));
        _ = text.Append("\n\n<color=").Append(HeaderColour).Append('>').Append(header).Append("</color>");

        foreach (Material material in Materials)
        {
            int carried = player.GetInventory().CountItems(material.Name);
            int stored = CountIn(chests, material.Name);
            string colour = Colour(carried, stored, material.Need);
            string line = localization.Localize("$betterchests_upgrade_material", localization.Localize(material.Name),
                Number(material.Need), Number(carried), Number(stored));
            _ = text.Append("\n<color=").Append(colour).Append('>').Append(line).Append("</color>");
        }

        return text.ToString();
    }

    /// <summary>
    /// Adds the chests holding a material the player is short of for the item's next upgrade.
    /// </summary>
    public static void ChestsToVisit(ItemDrop.ItemData item, List<Container> chests, HashSet<Container> result)
    {
        Player player = Player.m_localPlayer;
        if (!Enabled || player == null || item == null || !NextUpgrade(player, item, out _, out _))
        {
            return;
        }

        foreach (Material material in Materials)
        {
            if (player.GetInventory().CountItems(material.Name) >= material.Need)
            {
                continue;
            }

            foreach (Container chest in chests)
            {
                if (chest != null && chest.GetInventory().CountItems(material.Name) > 0)
                {
                    _ = result.Add(chest);
                }
            }
        }
    }

    /// <summary>
    /// The recipe and quality level of the item's next upgrade, with its materials in <see cref="Materials"/>.
    /// False when it's at its highest quality, has no recipe, or the player doesn't know the recipe.
    /// </summary>
    private static bool NextUpgrade(Player player, ItemDrop.ItemData item, out Recipe recipe, out int quality)
    {
        Materials.Clear();
        recipe = null;
        quality = item.m_quality + 1;
        if (item.m_shared.m_maxQuality <= 1 || item.m_quality >= item.m_shared.m_maxQuality || ObjectDB.instance == null)
        {
            return false;
        }

        recipe = ObjectDB.instance.GetRecipe(item);
        if (recipe == null || !player.IsRecipeKnown(item.m_shared.m_name))
        {
            return false;
        }

        foreach (Piece.Requirement requirement in recipe.m_resources)
        {
            // Idols (upgrader resources) are only used at the upgrader, not at a bench, which leaves them out too.
            int need = requirement.m_resItem != null && !requirement.m_upgraderResource ? requirement.GetAmount(quality) : 0;
            if (need > 0)
            {
                Materials.Add(new Material(requirement.m_resItem.m_itemData.m_shared.m_name, need));
            }
        }

        return Materials.Count > 0;
    }

    /// <summary>
    /// Green when carried, amber when the chests make up the rest, red when there isn't enough nearby.
    /// </summary>
    private static string Colour(int carried, int stored, int need)
    {
        return (carried >= need, carried + stored >= need) switch
        {
            (true, _) => EnoughColour,
            (false, true) => InChestsColour,
            _ => MissingColour,
        };
    }

    private static int CountIn(List<Container> chests, string name)
    {
        int count = 0;
        foreach (Container chest in chests)
        {
            if (chest != null)
            {
                count += chest.GetInventory().CountItems(name);
            }
        }

        return count;
    }

    private static string Number(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
