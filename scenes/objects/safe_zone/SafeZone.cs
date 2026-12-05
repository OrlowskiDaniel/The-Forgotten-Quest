using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A place monsters can't enter (village square, inside the church): enemies stop at its edge and
/// lose interest in a player standing inside, and spawners don't spawn in it. Give it one
/// CollisionShape2D with a RectangleShape2D. Optionally shows a message when the player walks in.
/// Layer: none, mask: player.
/// </summary>
[GlobalClass]
public partial class SafeZone : Area2D
{
    /// <summary>Shown once per visit when the player enters, e.g. "The village lights keep monsters away".</summary>
    [Export] public string EnterMessage { get; set; } = "";
    /// <summary>Only show EnterMessage at night (when it matters).</summary>
    [Export] public bool MessageOnlyAtNight { get; set; } = true;

    private static readonly List<SafeZone> Zones = new();
    private Rect2 _rect;

    /// <summary>Is this world position inside any safe zone of the current level?</summary>
    public static bool IsSafe(Vector2 globalPosition)
    {
        foreach (SafeZone zone in Zones)
            if (zone._rect.HasPoint(globalPosition))
                return true;
        return false;
    }

    public override void _EnterTree() => Zones.Add(this);
    public override void _ExitTree() => Zones.Remove(this);

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = CollisionLayers.Player;
        Monitorable = false;
        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { Shape: RectangleShape2D rect } shape)
            _rect = new Rect2(shape.GlobalPosition - rect.Size / 2f, rect.Size);
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player || string.IsNullOrEmpty(EnterMessage))
            return;
        if (MessageOnlyAtNight && !DayNight.Instance.IsNight)
            return;
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, EnterMessage);
    }
}
