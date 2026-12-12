using Godot;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A one-way platform that floats back and forth between where it is placed and Offset, pausing at
/// each end. Draws Texture tiled across Width (origin = top-left corner of the walkable top).
/// The player rides along (AnimatableBody2D with sync to physics).
/// </summary>
[GlobalClass]
public partial class MovingPlatform : AnimatableBody2D
{
    [Export] public Texture2D Texture { get; set; }
    [Export] public float Width { get; set; } = 48f;
    /// <summary>Height of the drawn texture (the collision is a thin one-way strip at the top).</summary>
    [Export] public float Height { get; set; } = 16f;
    /// <summary>Second stop, relative to the start.</summary>
    [Export] public Vector2 Offset { get; set; } = new(96, 0);
    /// <summary>Seconds for one trip.</summary>
    [Export] public float TravelTime { get; set; } = 2.4f;
    [Export] public float PauseTime { get; set; } = 0.6f;
    /// <summary>Start part-way through the cycle (0..1), so neighbouring platforms don't move in step.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Phase { get; set; }

    private Vector2 _start;
    private double _time;

    public override void _Ready()
    {
        CollisionLayer = CollisionLayers.World;
        CollisionMask = 0;
        SyncToPhysics = true;
        _start = Position;
        _time = Phase * Cycle;
        PlatformVisuals.Build(this, Texture, Width, Height);
    }

    private double Cycle => 2 * (TravelTime + PauseTime);

    public override void _PhysicsProcess(double delta)
    {
        _time = (_time + delta) % Cycle;
        // 0 → pause at start → travel out → pause at end → travel back.
        double t = _time;
        float along;
        if (t < PauseTime)
            along = 0f;
        else if (t < PauseTime + TravelTime)
            along = Ease((float)((t - PauseTime) / TravelTime));
        else if (t < 2 * PauseTime + TravelTime)
            along = 1f;
        else
            along = 1f - Ease((float)((t - 2 * PauseTime - TravelTime) / TravelTime));
        Position = (_start + Offset * along).Round();
    }

    private static float Ease(float x) => x * x * (3f - 2f * x);
}

/// <summary>Shared look for platforms: the texture tiled across the width + a one-way collision strip.</summary>
public static class PlatformVisuals
{
    public static void Build(CollisionObject2D body, Texture2D texture, float width, float height)
    {
        if (texture != null)
        {
            body.AddChild(new Sprite2D
            {
                Name = "Sprite",
                Texture = texture,
                Centered = false,
                RegionEnabled = true,
                RegionRect = new Rect2(0, 0, width, Mathf.Min(height, texture.GetHeight())),
                TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            });
        }
        body.AddChild(new CollisionShape2D
        {
            Name = "CollisionShape2D",
            Position = new Vector2(width * 0.5f, 3f),
            Shape = new RectangleShape2D { Size = new Vector2(width, 6f) },
            OneWayCollision = true,
        });
    }
}
