using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Weapons;

/// <summary>
/// A spell bolt fired from a StaffData. Flies in the aimed direction and curves down under the staff's
/// ProjectileGravity, hits the first enemy hurtbox (as a Hitbox, so knockback pushes away from the
/// bolt) or explodes on the ground/a wall, and fizzles after its lifetime.
/// Built in code: Projectile.Fire(...) is all a caller needs.
/// </summary>
public partial class Projectile : Hitbox
{
    private StaffData _staff;
    private Vector2 _velocity;
    private double _lifeLeft;
    private bool _done;
    private AnimatedSprite2D _sprite;

    /// <summary>Launch a bolt from globalPosition along direction (any angle; it is normalised).</summary>
    public static Projectile Fire(Node context, StaffData staff, Vector2 globalPosition, Vector2 direction, int damage)
    {
        if (staff == null || !context.IsInsideTree())
            return null;
        Node parent = SceneManager.Instance.CurrentLevel ?? context.GetTree().CurrentScene;
        var bolt = new Projectile
        {
            _staff = staff,
            _velocity = (direction == Vector2.Zero ? Vector2.Right : direction.Normalized()) * staff.ProjectileSpeed,
            _lifeLeft = staff.ProjectileLifetime,
            Damage = damage,
            Knockback = staff.Knockback,
            CollisionLayer = CollisionLayers.PlayerHitbox,
            CollisionMask = CollisionLayers.EnemyHurtbox | CollisionLayers.World,
            Monitorable = false,
            ZIndex = 5,
        };
        parent.AddChild(bolt);
        bolt.GlobalPosition = globalPosition;
        return bolt;
    }

    public override void _Ready()
    {
        base._Ready();
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = HitRadius } });
        if (_staff.ProjectileTexture != null)
        {
            _sprite = new AnimatedSprite2D
            {
                SpriteFrames = OneShotEffect.FramesFor(_staff.ProjectileTexture, 16f, 0, true),
                TextureFilter = TextureFilterEnum.Nearest,
                Scale = Vector2.One * _staff.ProjectileScale,
                Rotation = _velocity.Angle() - Mathf.DegToRad(_staff.ProjectileTextureAngle),
            };
            AddChild(_sprite);
            _sprite.Play("play");
        }
        AddChild(new PointLight2D
        {
            Texture = MakeGlow(),
            Color = _staff.LightColor,
            Energy = 0.8f,
            TextureScale = 0.75f,
            BlendMode = Light2D.BlendModeEnum.Add,
        });
        HitLanded += hurtbox =>
        {
            if (_staff.PoisonSeconds > 0 && hurtbox.GetParent() is Actors.Enemy enemy)
                enemy.ApplyPoison(_staff.PoisonSeconds);
            Explode();
        };
        BodyEntered += _ => Explode();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done)
            return;
        _velocity.Y += _staff.ProjectileGravity * (float)delta;
        Vector2 from = GlobalPosition;
        Vector2 to = from + _velocity * (float)delta;

        // Sweep a ray along this step (plus the bolt's radius) so it bursts ON the ground or a wall,
        // never inside or past it. The Area2D's own BodyEntered only notices a frame too late.
        Vector2 dir = _velocity.Normalized();
        var query = PhysicsRayQueryParameters2D.Create(from, to + dir * HitRadius, CollisionLayers.World);
        var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0)
        {
            GlobalPosition = (Vector2)hit["position"] - dir * 2f;
            Explode(1f, (Vector2)hit["normal"]);
            return;
        }
        GlobalPosition = to;
        if (_sprite != null)
            _sprite.Rotation = _velocity.Angle() - Mathf.DegToRad(_staff.ProjectileTextureAngle); // nose follows the arc
        _lifeLeft -= delta;
        if (_lifeLeft <= 0)
            Explode(0.5f);
    }

    protected override bool CanHit(Hurtbox hurtbox) => !hurtbox.IgnoresProjectiles;

    private const float HitRadius = 5f;

    /// <param name="surfaceNormal">Set when it hit the ground/a wall: the burst sits on the surface and the sparks fly off it.</param>
    private void Explode(float size = 1f, Vector2 surfaceNormal = default)
    {
        if (_done)
            return;
        _done = true;
        SetDeferred(Area2D.PropertyName.Monitoring, false);
        Vector2 at = GlobalPosition + surfaceNormal * 5f;
        OneShotEffect.Spawn(this, _staff.ImpactTexture, at, 30f, false, _staff.ImpactScale * size);
        SpawnSparks(at, surfaceNormal == default ? -_velocity.Normalized() : surfaceNormal, size);
        AudioManager.Instance.PlaySfx(_staff.ImpactSound);
        QueueFree();
    }

    /// <summary>A small handful of single-pixel embers (or droplets) that pop out of the burst and fall.</summary>
    private void SpawnSparks(Vector2 at, Vector2 away, float size)
    {
        Node parent = GetParent();
        if (parent == null || _staff.SparkCount <= 0)
            return;
        // Hot and light at first, then the staff's colour, then darker as they fade.
        Color main = _staff.SparkColor;
        Color end = main.Darkened(0.35f);
        end.A = 0f;
        var ramp = new Gradient();
        ramp.SetColor(0, main.Lerp(new Color(1f, 1f, 0.75f), 0.6f));
        ramp.SetColor(1, end);
        ramp.AddPoint(0.45f, main);
        var sparks = new CpuParticles2D
        {
            Amount = Mathf.Max(1, Mathf.RoundToInt(_staff.SparkCount * size)),
            OneShot = true,
            Explosiveness = 0.9f,
            Lifetime = 0.45,
            Direction = away == Vector2.Zero ? Vector2.Up : away,
            Spread = 75f,
            InitialVelocityMin = 40f,
            InitialVelocityMax = 105f,
            Gravity = new Vector2(0, 320f),
            DampingMin = 20f,
            DampingMax = 40f,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 2f,
            ColorRamp = ramp,
            TextureFilter = TextureFilterEnum.Nearest,
            ZIndex = ZIndex + 1,
            Emitting = false,
        };
        parent.AddChild(sparks);
        sparks.GlobalPosition = at.Round();
        sparks.Emitting = true;
        sparks.GetTree().CreateTimer(0.8).Timeout += sparks.QueueFree;
    }

    private static GradientTexture2D MakeGlow()
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1, 1, 1, 0));
        return new GradientTexture2D
        {
            Gradient = gradient,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = 64,
            Height = 64,
        };
    }
}
