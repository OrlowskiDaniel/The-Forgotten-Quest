using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;

namespace TheForgottenQuest.Autoload;

/// <summary>Something the player put down in a level (a chest). Recreated when the level loads again.</summary>
public sealed record PlacedObject(string Id, string LevelPath, string ScenePath, Vector2 Position);

/// <summary>Run data that survives level changes: health, XP, inventory, checkpoint and story flags.</summary>
public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	// Starting values: see vault doc "07 - Balance & Tuning Sheet".
	[Export] public int StartMaxHealth { get; set; } = 10;
	[Export] public int BaseXpToLevel { get; set; } = 20;
	[Export] public int MaxHealthPerLevel { get; set; } = 2;
	/// <summary>Every this many levels the player hits 1 harder.</summary>
	[Export] public int LevelsPerDamageBonus { get; set; } = 3;
	/// <summary>Time of day a new run starts at (0 = midnight, 0.5 = noon). See DayNight.</summary>
	[Export] public float StartTimeOfDay { get; set; } = 0.3f;

	public int MaxHealth { get; private set; }
	public int Health { get; private set; }
	public int Xp { get; private set; }
	public int Level { get; private set; } = 1;
	public int XpToNextLevel => BaseXpToLevel * Level;
	/// <summary>Extra damage on every hit from levelling up.</summary>
	public int DamageBonus => (Level - 1) / Mathf.Max(1, LevelsPerDamageBonus);

	/// <summary>Day counter (starts at 1) and time of day 0..1. Driven by the DayNight autoload.</summary>
	public int Day { get; set; } = 1;
	public float TimeOfDay { get; set; }

	/// <summary>Trees cut down: tree id → day it was felled (it grows back the next morning).</summary>
	public Dictionary<StringName, int> FelledTrees { get; } = new();
	/// <summary>Chests (and other placeables) the player put down, in every level.</summary>
	public List<PlacedObject> PlacedObjects { get; } = new();
	/// <summary>Chest contents by PlacedObject.Id.</summary>
	public Dictionary<string, ChestStorage> Chests { get; } = new();

	/// <summary>Hotbar (slots 0-8) + backpack. See scripts/inventory/Inventory.cs.</summary>
	public PlayerInventory Inventory { get; } = new();
	/// <summary>Worn armour. See scripts/inventory/Equipment.cs.</summary>
	public PlayerEquipment Equipment { get; } = new();
	/// <summary>The weapon or tool in the player's hand (selected hotbar slot), or null.</summary>
	public WeaponData CurrentWeapon => Inventory.SelectedWeapon;

	/// <summary>Quest keys and story items that don't take an inventory slot (castle key, clues).</summary>
	public HashSet<StringName> Items { get; } = new();
	public HashSet<StringName> StoryFlags { get; } = new();

	/// <summary>Level scene + position to respawn at.</summary>
	public string CheckpointScene { get; set; } = "";
	public Vector2 CheckpointPosition { get; set; }

	public override void _EnterTree() => Instance = this;

	public override void _Ready() => ResetRun();

	public void ResetRun()
	{
		MaxHealth = StartMaxHealth;
		Health = MaxHealth;
		Xp = 0;
		Level = 1;
		Inventory.Clear();
		Equipment.Clear();
		Items.Clear();
		StoryFlags.Clear();
		CheckpointScene = "";
		CheckpointPosition = Vector2.Zero;
		Day = 1;
		TimeOfDay = StartTimeOfDay;
		FelledTrees.Clear();
		PlacedObjects.Clear();
		Chests.Clear();
		EventBus.Instance?.EmitSignal(EventBus.SignalName.XpChanged, Xp, XpToNextLevel);
	}

	/// <summary>Puts back health, XP and level from a save file (SaveManager). Announces the new values.</summary>
	public void RestoreStats(int maxHealth, int health, int xp, int level)
	{
		Level = Mathf.Max(1, level);
		MaxHealth = Mathf.Max(1, maxHealth);
		// A save is never written while dead, but never load straight into a death either.
		Health = Mathf.Clamp(health, 1, MaxHealth);
		Xp = Mathf.Max(0, xp);
		EventBus.Instance?.EmitSignal(EventBus.SignalName.XpChanged, Xp, XpToNextLevel);
		EventBus.Instance?.EmitSignal(EventBus.SignalName.PlayerHealthChanged, Health, MaxHealth);
	}

	public ChestStorage GetChest(string id)
	{
		if (!Chests.TryGetValue(id, out ChestStorage chest))
			Chests[id] = chest = new ChestStorage();
		return chest;
	}

	public void SetHealth(int value)
	{
		Health = Mathf.Clamp(value, 0, MaxHealth);
		EventBus.Instance.EmitSignal(EventBus.SignalName.PlayerHealthChanged, Health, MaxHealth);
		if (Health == 0)
			EventBus.Instance.EmitSignal(EventBus.SignalName.PlayerDied);
	}

	public void AddXp(int amount)
	{
		if (amount <= 0)
			return;
		Xp += amount;
		while (Xp >= XpToNextLevel)
		{
			Xp -= XpToNextLevel;
			Level++;
			MaxHealth += MaxHealthPerLevel;
			Health = MaxHealth;
			EventBus.Instance.EmitSignal(EventBus.SignalName.LevelUp, Level);
			EventBus.Instance.EmitSignal(EventBus.SignalName.PlayerHealthChanged, Health, MaxHealth);
		}
		EventBus.Instance.EmitSignal(EventBus.SignalName.XpChanged, Xp, XpToNextLevel);
	}

	public void AddItem(StringName itemId)
	{
		if (Items.Add(itemId))
			EventBus.Instance.EmitSignal(EventBus.SignalName.ItemPicked, itemId);
	}

	public bool HasItem(StringName itemId) => Items.Contains(itemId);
}
