using Godot;
using TheForgottenQuest.Components;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Actors;

/// <summary>
/// A root that bursts out of the ground (Forest Guardian attack). First a glowing crack shows where
/// it will come up (Telegraph seconds, the time to dodge), then the root shoots up and hurts for
/// ActiveTime, then sinks back. Built in code: RootSpike.Spawn(...).
/// </summary>
public partial class RootSpike : Node2D
{
    private Texture2D _texture;
    private float _telegraph;
    private int _damage;
    private double _time;
    private bool _erupted;
    private Hitbox _hitbox;
    private Sprite2D _sprite;
    private CpuParticles2D _dust;

    private const float ActiveTime = 0.45f;
    private const float RiseTime = 0.08f;
    private static readonly Color CrackColor = new("8f62df");

    public static RootSpike Spawn(Node parent, Texture2D texture, Vector2 groundPosition, float telegraph, int damage)
    {
        var spike = new RootSpike { _texture = texture, _telegraph = telegraph, _damage = damage, ZIndex = 3 };
        parent.AddChild(spike);
        spike.GlobalPosition = groundPosition;
        return spike;
    }

    public override void _Ready()
    {
        _dust = new CpuParticles2D
        {
            Amount = 10,
            Lifetime = 0.5,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(10, 1),
            Direction = Vector2.Up,
            Spread = 30f,
            InitialVelocityMin = 10f,
            InitialVelocityMax = 35f,
            Gravity = new Vector2(0, 60),
            ScaleAmountMin = 1f,
            ScaleAmountMax = 2f,
            Color = CrackColor,
        };
        AddChild(_dust);

        if (_texture != null)
        {
            _sprite = new Sprite2D
            {
                Texture = _texture,
                Centered = false,
                Offset = new Vector2(-_texture.GetWidth() * 0.5f, -_texture.GetHeight()),
                TextureFilter = TextureFilterEnum.Nearest,
                Scale = new Vector2(1, 0),
            };
            AddChild(_sprite);
        }
        _hitbox = new Hitbox
        {
            Damage = _damage,
            Knockback = 160f,
            CollisionLayer = CollisionLayers.EnemyHitbox,
            CollisionMask = CollisionLayers.PlayerHurtbox,
            Monitorable = false,
            Monitoring = false,
        };
        _hitbox.AddChild(new CollisionShape2D { Position = new Vector2(0, -22), Shape = new RectangleShape2D { Size = new Vector2(18, 44) } });
        AddChild(_hitbox);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
        if (!_erupted && _time >= _telegraph)
            Erupt();
        if (!_erupted)
            return;
        double since = _time - _telegraph;
        if (_sprite != null)
        {
            float rise = since < RiseTime ? (float)(since / RiseTime)
                : since < RiseTime + ActiveTime ? 1f
                : 1f - (float)((since - RiseTime - ActiveTime) / 0.3);
            _sprite.Scale = new Vector2(1, Mathf.Clamp(rise, 0, 1));
        }
        if (since > RiseTime + ActiveTime)
            _hitbox.SetDeferred(Area2D.PropertyName.Monitoring, false);
        if (since > RiseTime + ActiveTime + 0.3)
            QueueFree();
    }

    public override void _Draw()
    {
        if (_erupted)
            return;
        // The warning crack: grows and pulses faster as the eruption comes closer.
        float t = Mathf.Clamp((float)(_time / Mathf.Max(_telegraph, 0.01f)), 0, 1);
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)_time * (8f + 20f * t));
        float width = 8f + 10f * t;
        DrawRect(new Rect2(-width, -2, width * 2, 3), new Color(0.05f, 0.02f, 0.08f, 0.8f));
        DrawRect(new Rect2(-width * 0.7f, -1, width * 1.4f, 1), new Color(CrackColor, 0.4f + 0.6f * pulse));
    }

    private void Erupt()
    {
        _erupted = true;
        _dust.Amount = 16;
        _dust.InitialVelocityMax = 90f;
        _hitbox.SetDeferred(Area2D.PropertyName.Monitoring, true);
        QueueRedraw();
    }
}
