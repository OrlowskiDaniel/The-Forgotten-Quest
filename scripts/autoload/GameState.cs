using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;

namespace TheForgottenQuest.Autoload;

/// <summary>Run data that survives level changes: health, XP, inventory, checkpoint and story flags.</summary>
public partial class GameState : Node
{
    public static GameState Instance { get; private set; }

    // Starting values: see vault doc "07 - Balance & Tuning Sheet".
    [Export] public int StartMaxHealth { get; set; } = 10;
    [Export] public int BaseXpToLevel { get; set; } = 20;
    [Export] public int MaxHealthPerLevel { get; set; } = 2;

    public int MaxHealth { get; private set; }
    public int Health { get; private set; }
    public int Xp { get; private set; }
    public int Level { get; private set; } = 1;
    public int XpToNextLevel => BaseXpToLevel * Level;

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
