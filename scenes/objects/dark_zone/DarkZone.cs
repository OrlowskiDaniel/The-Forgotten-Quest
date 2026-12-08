using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Actors;

namespace TheForgottenQuest.Levels;

/// <summary>
/// An area with limited visibility (a cave, the thick of the forest). While the player stands in it
/// the Level darkens towards Level.DarkZoneTint by Darkness; the player's own light and placed torches
/// are then all that shows the way. Area2D on no layer, mask: player. Size comes from its
/// CollisionShape2D (RectangleShape2D) child, which is built in code when missing.
/// </summary>
[GlobalClass]
public partial class DarkZone : Area2D
{
    [Export(PropertyHint.Range, "0,1")] public float Darkness { get; set; } = 0.85f;
    /// <summary>Size of the zone when it has no CollisionShape2D child.</summary>
    [Export] public Vector2 Size { get; set; } = new(400, 240);
    /// <summary>Shown once when the player first walks in.</summary>
    [Export] public string EnterMessage { get; set; } = "";

    private static readonly List<DarkZone> Inside = new();

    /// <summary>Darkness of the zone the player is in (0 = none).</summary>
    public static float CurrentDarkness
    {
        get
        {
            float darkest = 0f;
            foreach (DarkZone zone in Inside)
                if (IsInstanceValid(zone))
                    darkest = Mathf.Max(darkest, zone.Darkness);
            return darkest;
        }
    }

    private bool _shownMessage;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = Utils.CollisionLayers.Player;
        Monitorable = false;
        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D") == null)
            AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = new RectangleShape2D { Size = Size } });
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _ExitTree() => Inside.Remove(this);

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player || Inside.Contains(this))
            return;
        Inside.Add(this);
        if (!_shownMessage && !string.IsNullOrEmpty(EnterMessage))
        {
            _shownMessage = true;
            Autoload.EventBus.Instance.EmitSignal(Autoload.EventBus.SignalName.NotificationRequested, EnterMessage);
        }
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is Player)
            Inside.Remove(this);
    }
}
