using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Actors;

/// <summary>
/// Draws the selected weapon/tool in the player's fist. Every frame it reads the body sprite's
/// animation + frame, looks up the hand position in HandPoses, and puts the item's GripPoint there,
/// rotated to the pose's angle. Mirrored when the player faces left.
/// While Swinging is on it also feeds the WeaponTrail with the blade's position.
/// Place it as a sibling of the body sprite (same position).
/// </summary>
public partial class HeldItem : Node2D
{
    [Export] public AnimatedSprite2D Body { get; set; }
    /// <summary>Optional: the arc drawn behind the blade during attacks (a sibling under the Player).</summary>
    [Export] public WeaponTrail Trail { get; set; }
    /// <summary>In-between trail samples added when the pose jumps to the next animation frame.</summary>
    [Export(PropertyHint.Range, "0,16")] public int TrailSubsteps { get; set; } = 6;

    /// <summary>Set by the Attack state: the trail only follows the blade while this is on.</summary>
    public bool Swinging
    {
        get => _swinging;
        set
        {
            if (value == _swinging)
                return;
            _swinging = value;
            _hasLastPose = false;
            if (value)
                Trail?.Clear(); // a new swing starts a new ribbon; the old one may still be fading
        }
    }

    private Sprite2D _sprite;
    private HandPoses _poses;
    private WeaponData _weapon;
    private bool _swinging;

    // Blade in texture space, measured once per weapon: from the grip to the furthest opaque pixel.
    private float _bladeAngle;   // radians, texture space
    private float _bladeLength;  // texture pixels

    private bool _hasLastPose;
    private Vector2 _lastHand;
    private float _lastAngle;

    public override void _Ready()
    {
        _sprite = new Sprite2D { Centered = false, TextureFilter = TextureFilterEnum.Nearest };
        AddChild(_sprite);
        EventBus.Instance.HotbarSelectionChanged += OnSelectionChanged;
        OnSelectionChanged(0);
    }

    public override void _ExitTree() => EventBus.Instance.HotbarSelectionChanged -= OnSelectionChanged;

    public void SetPoses(HandPoses poses) => _poses = poses;

    public override void _Process(double delta)
    {
        if (_weapon == null || _poses == null || Body == null
            || !_poses.TryGet(Body.Animation, Body.Frame, out HandPose pose) || pose.Hidden)
        {
            _sprite.Visible = false;
            _hasLastPose = false;
            return;
        }

        _sprite.Visible = Body.Visible;
        Modulate = Body.Modulate;
        Position = Body.Position;
        Scale = new Vector2(Body.FlipH ? -1 : 1, 1);
        ZIndex = pose.Behind ? -1 : 1;

        // Frame pixels → local: the body sprite is centred on its frame.
        Vector2 hand = pose.Hand - _poses.FrameSize / 2f + Body.Offset;
        float rotation = Mathf.DegToRad(pose.BladeAngleDegrees - _weapon.TextureAngle);
        _sprite.Position = hand;
        _sprite.Rotation = rotation;
        _sprite.Offset = -_weapon.GripPoint;
        _sprite.Scale = Vector2.One * _weapon.HeldScale;

        if (_swinging && Trail != null)
            FeedTrail(hand, rotation + _bladeAngle);
    }

    private void FeedTrail(Vector2 hand, float angle)
    {
        Trail.ZIndex = ZIndex;
        float length = _bladeLength * _weapon.HeldScale;
        if (_hasLastPose && (hand != _lastHand || !Mathf.IsEqualApprox(angle, _lastAngle)))
        {
            // Sweep from the previous pose to this one around the hand, the short way round.
            float sweep = Mathf.AngleDifference(_lastAngle, angle);
            for (int i = 1; i <= TrailSubsteps; i++)
            {
                float t = i / (float)(TrailSubsteps + 1);
                AddTrailSample(_lastHand.Lerp(hand, t), _lastAngle + sweep * t, length);
            }
        }
        AddTrailSample(hand, angle, length);
        _hasLastPose = true;
        _lastHand = hand;
        _lastAngle = angle;
    }

    /// <summary>Local (hand-space) blade → the trail's space, through this node's flip.</summary>
    private void AddTrailSample(Vector2 hand, float angle, float length)
    {
        Vector2 tip = hand + Vector2.FromAngle(angle) * length;
        Transform2D toTrail = Trail.GetGlobalTransform().AffineInverse() * GetGlobalTransform();
        Trail.AddSample(toTrail * hand, toTrail * tip);
    }

    private void OnSelectionChanged(int slot)
    {
        _weapon = GameState.Instance.CurrentWeapon;
        _sprite.Texture = _weapon?.InHandTexture;
        _hasLastPose = false;
        Trail?.Clear();
        Trail?.SetColor(_weapon?.TrailColor ?? Colors.Transparent);
        MeasureBlade();
    }

    /// <summary>
    /// Finds the blade tip: the opaque pixel furthest from the grip along TextureAngle. Works for any
    /// item drawn in the house style without extra data per weapon.
    /// </summary>
    private void MeasureBlade()
    {
        _bladeAngle = 0f;
        _bladeLength = 0f;
        Texture2D texture = _weapon?.InHandTexture;
        if (texture == null)
            return;

        Vector2 dir = Vector2.FromAngle(Mathf.DegToRad(_weapon.TextureAngle));
        Vector2 tip = _weapon.GripPoint + dir * texture.GetSize().Length() * 0.5f; // fallback
        Image image = texture.GetImage();
        if (image != null)
        {
            if (image.IsCompressed())
                image.Decompress();
            float best = float.MinValue;
            for (int y = 0; y < image.GetHeight(); y++)
            {
                for (int x = 0; x < image.GetWidth(); x++)
                {
                    if (image.GetPixel(x, y).A < 0.5f)
                        continue;
                    Vector2 p = new(x + 0.5f, y + 0.5f);
                    float along = (p - _weapon.GripPoint).Dot(dir);
                    if (along > best)
                    {
                        best = along;
                        tip = p;
                    }
                }
            }
        }
        Vector2 blade = tip - _weapon.GripPoint;
        _bladeAngle = blade.Angle();
        _bladeLength = blade.Length();
    }
}
