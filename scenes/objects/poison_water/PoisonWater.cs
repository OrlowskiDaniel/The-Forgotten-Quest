using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A pool of cursed swamp water. Standing in it hurts (Damage every DamageInterval), poisons the
/// player and bounces them up so they can jump out. Enemies avoid it like a ledge (no floor).
/// Draws itself: a ColorRect of Size with the poison_water shader, its top edge at the node's origin.
/// Put the pool's floor (or a pit) below it; the water itself is not solid.
/// </summary>
[GlobalClass]
public partial class PoisonWater : Area2D
{
    [Export] public Vector2 Size { get; set; } = new(128, 48);
    [Export] public int Damage { get; set; } = 1;
    [Export] public float DamageInterval { get; set; } = 0.9f;
    [Export] public float PoisonSeconds { get; set; } = 6f;
    /// <summary>Upward speed given on each hit, so the player can climb out.</summary>
    [Export] public float BounceSpeed { get; set; } = 230f;
    [Export] public Color WaterColor { get; set; } = new("537d28");
    [Export] public AudioStream HurtSound { get; set; }

    private double _tick;
    private Player _player;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = CollisionLayers.Player;
        Monitorable = false;
        AddChild(new CollisionShape2D
        {
            Position = new Vector2(Size.X * 0.5f, Size.Y * 0.5f + 6f), // a little below the surface
            Shape = new RectangleShape2D { Size = new Vector2(Size.X - 4f, Size.Y) },
        });

        var water = new ColorRect
        {
            Size = Size,
            Color = WaterColor,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 3, // in front of the player's legs: they wade in it
        };
        if (GD.Load<Shader>("res://assets/shaders/poison_water.gdshader") is { } shader)
        {
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("water_color", WaterColor);
            material.SetShaderParameter("size", Size);
            water.Material = material;
        }
        AddChild(water);

        AddChild(new PointLight2D
        {
            Texture = Levels.Level.MakeLightTexture(Mathf.RoundToInt(Mathf.Max(Size.X, 64) * 0.6f)),
            Position = new Vector2(Size.X * 0.5f, 4),
            Color = WaterColor.Lightened(0.3f),
            Energy = 0.5f,
            BlendMode = Light2D.BlendModeEnum.Add,
        });

        BodyEntered += body =>
        {
            if (body is Player player)
            {
                _player = player;
                _tick = 0; // hurts straight away
            }
        };
        BodyExited += body =>
        {
            if (body == _player)
                _player = null;
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player == null || !IsInstanceValid(_player) || _player.Health.IsDead)
            return;
        _tick -= delta;
        if (_tick > 0)
            return;
        _tick = DamageInterval;
        _player.Health.TakeDamage(Damage);
        _player.ApplyPoison(PoisonSeconds);
        _player.Velocity = new Vector2(_player.Velocity.X, -BounceSpeed);
        _player.Shake(2f, 0.15f);
        Autoload.AudioManager.Instance.PlaySfx(HurtSound);
    }
}
