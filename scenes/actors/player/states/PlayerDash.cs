using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>
/// Quick burst in the facing direction (or the held direction). No gravity while dashing.
/// Looks: a dust puff where the dash starts, pale after-images of the player along the path and
/// thin wind streaks that whip past the body (the hero_dash strip itself leans into the wind).
/// </summary>
public partial class PlayerDash : PlayerState
{
    [Export] public AudioStream DashSound { get; set; }

    [ExportGroup("Effect")]
    /// <summary>Strip played at the feet when the dash starts (square frames).</summary>
    [Export] public Texture2D DustTexture { get; set; }
    [Export] public float DustScale { get; set; } = 0.55f;
    /// <summary>Seconds between two after-images.</summary>
    [Export] public float GhostInterval { get; set; } = 0.03f;
    /// <summary>How long one after-image takes to fade out.</summary>
    [Export] public float GhostFadeTime { get; set; } = 0.22f;
    [Export] public Color GhostColor { get; set; } = new(0.82f, 0.95f, 1f, 0.5f);
    [Export] public Color GhostEndColor { get; set; } = new(0.7f, 0.88f, 1f, 0f);
    /// <summary>Additive ghosts glow at night but nearly vanish against a bright sky.</summary>
    [Export] public bool AdditiveGhosts { get; set; }

    [ExportGroup("Wind")]
    /// <summary>Wind streaks spawned per second while dashing.</summary>
    [Export] public float StreaksPerSecond { get; set; } = 70f;
    [Export] public Color StreakColor { get; set; } = new(0.78f, 0.92f, 1f, 1f);
    [Export] public float StreakFadeTime { get; set; } = 0.22f;
    /// <summary>Lengths of a streak in pixels (min, max).</summary>
    [Export] public Vector2 StreakLength { get; set; } = new(10, 30);

    private double _timeLeft;
    private double _ghostLeft;
    private double _streakBudget;
    private readonly RandomNumberGenerator _rng = new();
    private int _direction;
    private CanvasItemMaterial _ghostMaterial;

    public override void _Ready()
    {
        base._Ready();
        // Shared by all ghosts; the tint itself comes from Modulate.
        _ghostMaterial = new CanvasItemMaterial
        {
            BlendMode = AdditiveGhosts ? CanvasItemMaterial.BlendModeEnum.Add : CanvasItemMaterial.BlendModeEnum.Mix,
        };
    }

    public override void Enter()
    {
        float input = Player.GetMoveInput();
        _direction = input != 0f ? (input > 0 ? 1 : -1) : Player.Facing;
        Player.SetFacing(_direction);
        _timeLeft = Player.DashTime;
        _ghostLeft = 0;
        _streakBudget = 3; // a small gust right at the start
        Player.StartDashCooldown();
        Player.Play(Player.AnimDash);
        Player.Sprite.Frame = 0;
        AudioManager.Instance.PlaySfx(DashSound);

        // Dust kicked up behind the feet, facing away from the dash.
        if (Player.IsOnFloor())
            OneShotEffect.Spawn(Player, DustTexture, Player.GlobalPosition + new Vector2(-_direction * 6, -8),
                30f, _direction > 0, DustScale, new Color(1, 1, 1, 0.8f));
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.Velocity = new Vector2(_direction * Player.DashSpeed, 0);
        Player.MoveAndSlide();

        _ghostLeft -= delta;
        if (_ghostLeft <= 0)
        {
            _ghostLeft = GhostInterval;
            SpawnGhost();
        }

        _streakBudget += StreaksPerSecond * delta;
        while (_streakBudget >= 1)
        {
            _streakBudget--;
            SpawnStreak();
        }

        _timeLeft -= delta;
        if (_timeLeft > 0 && !Player.IsOnWall())
            return;

        Player.Velocity = new Vector2(_direction * Player.RunSpeed, 0);
        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
    }

    /// <summary>A thin line of wind beside the body that slides backwards and fades.</summary>
    private void SpawnStreak()
    {
        Node parent = Player.GetParent();
        if (parent == null)
            return;
        float length = _rng.RandfRange(StreakLength.X, StreakLength.Y);
        var line = new Line2D
        {
            Width = _rng.Randf() < 0.45f ? 2f : 1f,
            DefaultColor = StreakColor,
            Points = new[] { Vector2.Zero, new Vector2(-_direction * length, 0) },
            ZIndex = Player.ZIndex + (_rng.Randf() < 0.5f ? 1 : -1),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        // Fades from the front (bright) to the tail (clear).
        var gradient = new Gradient();
        gradient.SetColor(0, StreakColor);
        gradient.SetColor(1, new Color(StreakColor, 0f));
        line.Gradient = gradient;
        parent.AddChild(line);
        line.GlobalPosition = Player.GlobalPosition
            + new Vector2(_direction * _rng.RandfRange(-6, 14), -_rng.RandfRange(6, 56)).Round();

        Tween tween = line.CreateTween().SetParallel();
        tween.TweenProperty(line, "global_position:x", line.GlobalPosition.X - _direction * _rng.RandfRange(14, 30), StreakFadeTime);
        tween.TweenProperty(line, "modulate:a", 0f, StreakFadeTime);
        tween.Chain().TweenCallback(Callable.From(line.QueueFree));
    }

    /// <summary>A copy of the current body frame left behind in the world that fades out.</summary>
    private void SpawnGhost()
    {
        AnimatedSprite2D body = Player.Sprite;
        Texture2D frame = body.SpriteFrames?.GetFrameTexture(body.Animation, body.Frame);
        Node parent = Player.GetParent();
        if (frame == null || parent == null)
            return;

        var ghost = new Sprite2D
        {
            Texture = frame,
            FlipH = body.FlipH,
            Offset = body.Offset,
            Centered = body.Centered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Material = _ghostMaterial,
            Modulate = GhostColor,
            ZIndex = Player.ZIndex - 1,
        };
        parent.AddChild(ghost);
        ghost.GlobalPosition = body.GlobalPosition;

        Tween tween = ghost.CreateTween();
        tween.TweenProperty(ghost, "modulate", GhostEndColor, GhostFadeTime);
        tween.TweenCallback(Callable.From(ghost.QueueFree));
    }
}
