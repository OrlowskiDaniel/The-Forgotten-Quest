using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// Spawns EnemyScene around itself every Interval seconds while the player is within ActiveRange,
/// keeping at most MaxAlive alive. At night it spawns DayNight.SpawnRateMultiplier times as often
/// and allows that many more enemies. NightOnly spawners rest during the day. Never spawns inside a SafeZone.
/// </summary>
public partial class EnemySpawner : Marker2D
{
    [Export] public PackedScene EnemyScene { get; set; }
    [Export] public float Interval { get; set; } = 12f;
    [Export] public int MaxAlive { get; set; } = 2;
    /// <summary>Enemies appear somewhere within this many pixels left/right of the spawner.</summary>
    [Export] public float SpreadX { get; set; } = 48f;
    /// <summary>Only spawn while the player is closer than this (and further than MinPlayerDistance).</summary>
    [Export] public float ActiveRange { get; set; } = 480f;
    [Export] public float MinPlayerDistance { get; set; } = 96f;
    [Export] public bool NightOnly { get; set; }

    private double _timer;

    public override void _Ready() => _timer = Interval * 0.5f;

    public override void _PhysicsProcess(double delta)
    {
        if (EnemyScene == null)
            return;
        DayNight clock = DayNight.Instance;
        if (NightOnly && !clock.IsNight)
            return;

        _timer -= delta * clock.SpawnRateMultiplier;
        if (_timer > 0)
            return;
        _timer = Interval;

        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;
        float distance = player.GlobalPosition.DistanceTo(GlobalPosition);
        if (distance > ActiveRange || distance < MinPlayerDistance)
            return;
        int max = Mathf.RoundToInt(MaxAlive * clock.SpawnRateMultiplier);
        if (GetChildCount() >= max)
            return;

        Vector2 at = GlobalPosition + new Vector2((float)GD.RandRange(-SpreadX, SpreadX), 0);
        if (SafeZone.IsSafe(at))
            return;
        var enemy = EnemyScene.Instantiate<Node2D>();
        enemy.Position = at - GlobalPosition; // before AddChild, so the enemy's _Ready sees where it stands
        AddChild(enemy);
    }
}
