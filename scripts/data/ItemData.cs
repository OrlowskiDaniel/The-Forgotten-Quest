using Godot;

namespace TheForgottenQuest.Data;

/// <summary>How rare an item is. Shown (coloured) in the inventory tooltip.</summary>
public enum ItemRarity
{
	Common,
	Uncommon,
	Rare,
	Epic,
	Quest,
}

/// <summary>
/// Base for everything that can sit in an inventory slot: materials, weapons, tools, armour, consumables.
/// Create one .tres per item in resources/items/ (weapons in resources/weapons/).
/// </summary>
[GlobalClass]
public partial class ItemData : Resource
{
	/// <summary>Unique id, e.g. "iron_ore". Used for stacking, saving and crafting recipes.</summary>
	[Export] public StringName Id { get; set; } = "";
	[Export] public string DisplayName { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
	/// <summary>Shown in the hotbar and inventory (any size; it is fitted into the slot).</summary>
	[Export] public Texture2D Icon { get; set; }
	/// <summary>1 = does not stack (weapons, tools, armour).</summary>
	[Export(PropertyHint.Range, "1,999")] public int MaxStack { get; set; } = 1;
	[Export] public ItemRarity Rarity { get; set; } = ItemRarity.Common;
	/// <summary>Coins a merchant pays for one. 0 = the merchant won't buy it.</summary>
	[Export] public int SellValue { get; set; }

	/// <summary>The id used for stacking; falls back to the resource path when Id is empty.</summary>
	public StringName Key => !string.IsNullOrEmpty(Id) ? Id : (StringName)ResourcePath;

	public static Color RarityColor(ItemRarity rarity) => rarity switch
	{
		ItemRarity.Uncommon => new Color("1ebc73"),
		ItemRarity.Rare => new Color("4d9be6"),
		ItemRarity.Epic => new Color("a884f3"),
		ItemRarity.Quest => new Color("f9c22b"),
		_ => new Color("c7dcd0"),
	};
}
