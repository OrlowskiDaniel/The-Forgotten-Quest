using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A rotten platform: once the player stands on it, it shakes for ShakeTime, drops away and comes
/// back after RespawnTime. One-way, origin = top-left corner of the walkable top.
/// </summary>
[GlobalClass]
public partial class FallingPlatform : AnimatableBody2D
{
    [Export] public Texture2D Texture { get; set; }
    [Export] public float Width { get; set; } = 48f;
    [Export] public float Height { get; set; } = 16f;
    [Export] public float ShakeTime { get; set; } = 0.55f;
    [Export] public float RespawnTime { get; set; } = 3f;
    [Export] public AudioStream CrackSound { get; set; }

    private enum State { Idle, Shaking, Falling, Gone }

    private State _state = State.Idle;
    private Vector2 _home;
    private double _timer;
    private Area2D _feet;
    private CollisionShape2D _shape;
    private Node2D _sprite;

    public override void _Ready()
    {
        CollisionLayer = CollisionLayers.World;
        CollisionMask = 0;
        SyncToPhysics = false;
        _home = Position;
        PlatformVisuals.Build(this, Texture, Width, Height);
        _shape = GetNode<CollisionShape2D>("CollisionShape2D");
        _sprite = GetNodeOrNull<Node2D>("Sprite");

        // A thin sensor on top notices the player standing on it.
        _feet = new Area2D { CollisionLayer = 0, CollisionMask = CollisionLayers.Player, Monitorable = false };
        _feet.AddChild(new CollisionShape2D
        {
            Position = new Vector2(Width * 0.5f, -3f),
            Shape = new RectangleShape2D { Size = new Vector2(Width - 4f, 6f) },
        });
        AddChild(_feet);
    }

    public override void _PhysicsProcess(double delta)
    {
        switch (_state)
        {
            case State.Idle:
                foreach (Node2D body in _feet.GetOverlappingBodies())
                {
                    if (body is Player player && player.IsOnFloor() && player.Velocity.Y >= 0)
                    {
                        _state = State.Shaking;
                        _timer = ShakeTime;
                        Autoload.AudioManager.Instance.PlaySfx(CrackSound);
                        break;
                    }
                }
                break;
            case State.Shaking:
                _timer -= delta;
                if (_sprite != null)
                    _sprite.Position = new Vector2((float)GD.RandRange(-1.0, 1.0), 0).Round();
                if (_timer <= 0)
                {
                    _state = State.Falling;
                    _timer = 1.2;
                    if (_sprite != null)
                        _sprite.Position = Vector2.Zero;
                }
                break;
            case State.Falling:
                _timer -= delta;
                Position += new Vector2(0, (float)(260 * delta * (1.4 - _timer)));
                Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_timer, 0, 1));
                if (_timer < 0.9)
                    _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
                if (_timer <= 0)
                {
                    _state = State.Gone;
                    _timer = RespawnTime;
                    Visible = false;
                }
                break;
            case State.Gone:
                _timer -= delta;
                if (_timer <= 0)
                {
                    Position = _home;
                    Visible = true;
                    Modulate = new Color(1, 1, 1, 0);
                    CreateTween().TweenProperty(this, "modulate:a", 1f, 0.4);
                    _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
                    _state = State.Idle;
                }
                break;
        }
    }
}
