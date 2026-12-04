using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>
/// Quick burst in the facing direction (or the held direction). No gravity while dashing.
/// Looks: a dust puff where the dash starts and glowing after-images of the player along the path.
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
    [Export] public Color GhostColor { get; set; } = new(0.45f, 0.85f, 1f, 0.6f);
    [Export] public Color GhostEndColor { get; set; } = new(0.3f, 0.4f, 1f, 0f);
    /// <summary>Additive ghosts glow at night but nearly vanish against a bright sky.</summary>
    [Export] public bool AdditiveGhosts { get; set; }

    private double _timeLeft;
    private double _ghostLeft;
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

        _timeLeft -= delta;
        if (_timeLeft > 0 && !Player.IsOnWall())
            return;

        Player.Velocity = new Vector2(_direction * Player.RunSpeed, 0);
        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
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
