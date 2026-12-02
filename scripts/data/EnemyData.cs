using Godot;

namespace TheForgottenQuest.Data;

/// <summary>Stats for one enemy type. Create one .tres per enemy in resources/enemies/.</summary>
[GlobalClass]
public partial class EnemyData : Resource
{
    [Export] public string DisplayName { get; set; } = "";
    [Export] public int MaxHealth { get; set; } = 3;
    [Export] public int ContactDamage { get; set; } = 1;
    [Export] public int AttackDamage { get; set; } = 1;
    [Export] public float MoveSpeed { get; set; } = 40f;
    [Export] public float DetectRange { get; set; } = 96f;
    [Export] public int XpReward { get; set; } = 5;
}
