using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Data;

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

    public List<WeaponData> Weapons { get; } = new();
    public int CurrentWeaponIndex { get; private set; }
    public WeaponData CurrentWeapon => Weapons.Count > 0 ? Weapons[CurrentWeaponIndex] : null;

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
        Weapons.Clear();
        CurrentWeaponIndex = 0;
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

    public void AddWeapon(WeaponData weapon)
    {
        if (weapon == null || Weapons.Contains(weapon))
            return;
        Weapons.Add(weapon);
        EventBus.Instance.EmitSignal(EventBus.SignalName.ItemPicked, weapon.DisplayName);
    }

    public void SelectWeapon(int index)
    {
        if (index < 0 || index >= Weapons.Count || index == CurrentWeaponIndex)
            return;
        CurrentWeaponIndex = index;
        EventBus.Instance.EmitSignal(EventBus.SignalName.WeaponChanged, index);
    }

    public void AddItem(StringName itemId)
    {
        if (Items.Add(itemId))
            EventBus.Instance.EmitSignal(EventBus.SignalName.ItemPicked, itemId);
    }

    public bool HasItem(StringName itemId) => Items.Contains(itemId);
}
