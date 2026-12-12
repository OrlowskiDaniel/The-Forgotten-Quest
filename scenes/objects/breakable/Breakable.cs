using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A solid obstacle that can be destroyed: a wooden barricade (hit it Hits times with any weapon) or,
/// with DashOnly, a cracked wall that only gives way when the player dashes into it (secret areas).
/// Stays broken after a reload (story flag). Origin = bottom centre; Size is the solid part.
/// Builds its own body, hurtbox and sprite in code: place the node and set the exports.
/// </summary>
[GlobalClass]
public partial class Breakable : StaticBody2D
{
    [Export] public Texture2D Texture { get; set; }
    [Export] public Vector2 Size { get; set; } = new(24, 40);
    [Export] public int Hits { get; set; } = 3;
    /// <summary>Ignores weapons; breaks when the player dashes into it.</summary>
    [Export] public bool DashOnly { get; set; }
    [Export] public ItemData Drop { get; set; }
    [Export] public Vector2I DropAmount { get; set; } = new(1, 2);
    [Export] public Color DebrisColor { get; set; } = new("6e4c30");
    [Export] public AudioStream HitSound { get; set; }
    [Export] public AudioStream BreakSound { get; set; }
    /// <summary>Shown when hit with the wrong thing (a DashOnly wall struck with a sword).</summary>
    [Export] public string HintMessage { get; set; } = "";

    private StringName BrokenFlag => $"broken_{GetPath()}";

    private HealthComponent _health;
    private Sprite2D _sprite;
    private Area2D _dashSensor;
    private bool _broken;
    private bool _hinted;

    public override void _Ready()
    {
        if (GameState.Instance.StoryFlags.Contains(BrokenFlag))
        {
            QueueFree();
            return;
        }
        CollisionLayer = CollisionLayers.World;
        CollisionMask = 0;
        AddChild(new CollisionShape2D
        {
            Position = new Vector2(0, -Size.Y * 0.5f),
            Shape = new RectangleShape2D { Size = Size },
        });

        if (Texture != null)
        {
            _sprite = new Sprite2D
            {
                Texture = Texture,
                Centered = false,
                Offset = new Vector2(-Texture.GetWidth() * 0.5f, -Texture.GetHeight()),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            AddChild(_sprite);
        }

        _health = new HealthComponent { MaxHealth = Mathf.Max(1, Hits) };
        AddChild(_health);
        _health.Reset(Mathf.Max(1, Hits));
        _health.Died += Break;

        var hurtbox = new Hurtbox
        {
            CollisionLayer = CollisionLayers.EnemyHurtbox,
            CollisionMask = 0,
            Monitoring = false,
            Health = _health,
            InvulnerabilityTime = 0.15f,
            IgnoresProjectiles = true,
            // Weapon damage doesn't matter: every hit is one crack. Dash walls ignore weapons.
            DamageModifier = _ => DashOnly ? 0 : 1,
        };
        hurtbox.AddChild(new CollisionShape2D
        {
            Position = new Vector2(0, -Size.Y * 0.5f),
            Shape = new RectangleShape2D { Size = Size + new Vector2(6, 0) },
        });
        hurtbox.Hurt += OnHurt;
        AddChild(hurtbox);

        if (DashOnly)
        {
            _dashSensor = new Area2D { CollisionLayer = 0, CollisionMask = CollisionLayers.Player, Monitorable = false };
            _dashSensor.AddChild(new CollisionShape2D
            {
                Position = new Vector2(0, -Size.Y * 0.5f),
                Shape = new RectangleShape2D { Size = Size + new Vector2(14, -4) },
            });
            AddChild(_dashSensor);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_broken || _dashSensor == null)
            return;
        foreach (Node2D body in _dashSensor.GetOverlappingBodies())
        {
            if (body is Player { IsDashing: true } player)
            {
                player.Shake(4f, 0.25f);
                Break();
                return;
            }
        }
    }

    private void OnHurt(Hitbox hitbox)
    {
        if (_broken)
            return;
        if (DashOnly)
        {
            if (!_hinted && !string.IsNullOrEmpty(HintMessage))
            {
                _hinted = true;
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, HintMessage);
            }
            return;
        }
        AudioManager.Instance.PlaySfx(HitSound);
        if (_sprite == null)
            return;
        // Wobble and flash on every hit.
        Tween tween = CreateTween();
        _sprite.Modulate = new Color(1.4f, 1.3f, 1.2f);
        tween.TweenProperty(_sprite, "position:x", 2f, 0.04);
        tween.TweenProperty(_sprite, "position:x", -2f, 0.06);
        tween.TweenProperty(_sprite, "position:x", 0f, 0.04);
        tween.Parallel().TweenProperty(_sprite, "modulate", Colors.White, 0.15);
    }

    private void Break()
    {
        if (_broken)
            return;
        _broken = true;
        GameState.Instance.StoryFlags.Add(BrokenFlag);
        AudioManager.Instance.PlaySfx(BreakSound);
        SpawnDebris();
        if (Drop != null && SceneManager.Instance.CurrentLevel is { } level)
        {
            int count = GD.RandRange(DropAmount.X, Mathf.Max(DropAmount.X, DropAmount.Y));
            Pickup.Spawn(level, Drop, count, GlobalPosition + new Vector2((float)GD.RandRange(-10, 10), 0),
                GlobalPosition + new Vector2(0, -Size.Y * 0.5f));
        }
        if (DashOnly)
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "The wall crumbles - a hidden passage!");
        QueueFree();
    }

    private void SpawnDebris()
    {
        if (GetParent() is not Node parent)
            return;
        var debris = new CpuParticles2D
        {
            Amount = 18,
            OneShot = true,
            Explosiveness = 0.95f,
            Lifetime = 0.9,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = Size * 0.5f,
            Direction = Vector2.Up,
            Spread = 70f,
            InitialVelocityMin = 40f,
            InitialVelocityMax = 120f,
            Gravity = new Vector2(0, 500f),
            ScaleAmountMin = 2f,
            ScaleAmountMax = 3f,
            Color = DebrisColor,
            ZIndex = 4,
            Emitting = false,
        };
        parent.AddChild(debris);
        debris.GlobalPosition = GlobalPosition + new Vector2(0, -Size.Y * 0.5f);
        debris.Emitting = true;
        debris.GetTree().CreateTimer(1.2).Timeout += debris.QueueFree;
    }
}
