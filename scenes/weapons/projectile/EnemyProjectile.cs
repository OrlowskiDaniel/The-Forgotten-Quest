using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Weapons;

/// <summary>
/// An arrow (or thorn, or spit) shot by an enemy at the player. Flies straight towards where the
/// player was, sagging a little under Gravity, hurts the player on touch (enemy_hitbox layer) and
/// breaks on the ground or a wall. Built in code: EnemyProjectile.Fire(...).
/// </summary>
public partial class EnemyProjectile : Hitbox
{
    private Texture2D _texture;
    private float _textureAngle;
    private Vector2 _velocity;
    private float _gravity;
    private float _poisonSeconds;
    private double _lifeLeft = 2.5;
    private bool _done;
    private Sprite2D _sprite;

    private const float HitRadius = 4f;

    /// <param name="textureAngle">Degrees the art points to: -45 for icons drawn up-right, 0 for art pointing right.</param>
    public static EnemyProjectile Fire(Node context, Texture2D texture, float textureAngle, Vector2 from, Vector2 target,
        float speed, float gravity, int damage, float poisonSeconds = 0f)
    {
        if (!context.IsInsideTree())
            return null;
        Node parent = SceneManager.Instance?.CurrentLevel ?? context.GetTree().CurrentScene;
        Vector2 direction = (target - from).Normalized();
        if (direction == Vector2.Zero)
            direction = Vector2.Right;
        // Aim a little higher the further the target is, so the sag still reaches it.
        float flightTime = from.DistanceTo(target) / Mathf.Max(speed, 1f);
        Vector2 velocity = direction * speed + new Vector2(0, -0.5f * gravity * flightTime);
        var arrow = new EnemyProjectile
        {
            _texture = texture,
            _textureAngle = Mathf.DegToRad(textureAngle),
            _velocity = velocity,
            _gravity = gravity,
            _poisonSeconds = poisonSeconds,
            Damage = damage,
            Knockback = 90f,
            CollisionLayer = CollisionLayers.EnemyHitbox,
            CollisionMask = CollisionLayers.PlayerHurtbox,
            Monitorable = false,
            ZIndex = 5,
        };
        parent.AddChild(arrow);
        arrow.GlobalPosition = from;
        return arrow;
    }

    public override void _Ready()
    {
        base._Ready();
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = HitRadius } });
        if (_texture != null)
        {
            _sprite = new Sprite2D
            {
                Texture = _texture,
                TextureFilter = TextureFilterEnum.Nearest,
                Scale = Vector2.One * 0.6f,
            };
            AddChild(_sprite);
            UpdateRotation();
        }
        HitLanded += OnHitLanded;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done)
            return;
        _velocity.Y += _gravity * (float)delta;
        Vector2 from = GlobalPosition;
        Vector2 to = from + _velocity * (float)delta;
        var query = PhysicsRayQueryParameters2D.Create(from, to, CollisionLayers.World);
        if (GetWorld2D().DirectSpaceState.IntersectRay(query).Count > 0)
        {
            Break();
            return;
        }
        GlobalPosition = to;
        UpdateRotation();
        _lifeLeft -= delta;
        if (_lifeLeft <= 0)
            Break();
    }

    private void UpdateRotation()
    {
        if (_sprite != null)
            _sprite.Rotation = _velocity.Angle() - _textureAngle;
    }

    private void OnHitLanded(Hurtbox hurtbox)
    {
        if (_poisonSeconds > 0 && !hurtbox.LastHitBlocked && hurtbox.GetParent() is Player player)
            player.ApplyPoison(_poisonSeconds);
        Break();
    }

    private void Break()
    {
        if (_done)
            return;
        _done = true;
        SetDeferred(Area2D.PropertyName.Monitoring, false);
        OneShotEffect.Spawn(this, GD.Load<Texture2D>("res://assets/art/vfx/combat/hit_spark.png"), GlobalPosition, 30f, false, 0.35f);
        QueueFree();
    }
}
