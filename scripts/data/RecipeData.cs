using Godot;
using Godot.Collections;

namespace TheForgottenQuest.Data;

/// <summary>
/// One crafting recipe: Ingredients[i] × IngredientCounts[i] → Result × ResultCount.
/// Create one .tres per recipe in resources/recipes/ and list it on a crafting NPC (Npc.Recipes).
/// </summary>
[GlobalClass]
public partial class RecipeData : Resource
{
	[Export] public ItemData Result { get; set; }
	[Export] public int ResultCount { get; set; } = 1;
	[Export] public Array<ItemData> Ingredients { get; set; } = new();
	[Export] public Array<int> IngredientCounts { get; set; } = new();

	public int CountFor(int index) => index < IngredientCounts.Count ? Mathf.Max(1, IngredientCounts[index]) : 1;
}
