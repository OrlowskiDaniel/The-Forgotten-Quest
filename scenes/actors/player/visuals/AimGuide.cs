using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Actors;

/// <summary>
/// While a staff with StaffData.ShowAimGuide is in hand: a faint dotted line showing the arc the spell will fly (from the hand
/// towards the mouse cursor, falling under the staff's gravity), ending in a small ring where it would
/// hit the ground. Added to the Player in code; draws in world space (TopLevel).
/// </summary>
public partial class AimGuide : Node2D
{
    /// <summary>Seconds of flight between two dots.</summary>
    [Export] public float DotSpacing { get; set; } = 0.045f;
    [Export] public float DotAlpha { get; set; } = 0.9f;

    private Player _player;
    private bool _show;

    public override void _Ready()
    {
        _player = GetParent<Player>();
        TopLevel = true;
        ZIndex = 20;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    public override void _Process(double delta)
    {
        bool show = GameState.Instance?.CurrentWeapon is StaffData { ShowAimGuide: true }
                    && !_player.InputLocked
                    && !_player.Health.IsDead
                    && !GetTree().Paused;
        if (show || _show)
            QueueRedraw();
        _show = show;
    }

    public override void _Draw()
    {
        if (!_show || GameState.Instance.CurrentWeapon is not StaffData staff)
            return;

        Vector2 direction = _player.GetAimDirection();
        Vector2 position = _player.GetSpellOrigin(direction);
        Vector2 velocity = direction * staff.ProjectileSpeed;
        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
        Color color = staff.LightColor.Lerp(Colors.White, 0.35f);

        const float step = 1f / 60f;
        float sinceDot = DotSpacing; // a dot right at the hand
        for (float t = 0; t < staff.ProjectileLifetime; t += step)
        {
            Vector2 next = position + velocity * step;
            velocity.Y += staff.ProjectileGravity * step;

            // Stop where the bolt would hit the ground or a wall.
            var query = PhysicsRayQueryParameters2D.Create(position, next, CollisionLayers.World);
            var hit = space.IntersectRay(query);
            if (hit.Count > 0)
            {
                Vector2 at = (Vector2)hit["position"];
                DrawArc(at, 5f, 0, Mathf.Tau, 14, new Color(0, 0, 0, DotAlpha * 0.5f), 3f);
                DrawArc(at, 5f, 0, Mathf.Tau, 14, new Color(color, DotAlpha), 1f);
                return;
            }

            sinceDot += step;
            if (sinceDot >= DotSpacing)
            {
                sinceDot = 0;
                float fade = 1f - t / staff.ProjectileLifetime;
                Vector2 p = position.Round();
                // Dark rim so the dots read on a bright sky too.
                DrawRect(new Rect2(p - new Vector2(2, 2), new Vector2(4, 4)), new Color(0.1f, 0.05f, 0.05f, DotAlpha * 0.45f * fade));
                DrawRect(new Rect2(p - Vector2.One, new Vector2(2, 2)), new Color(color, DotAlpha * fade));
            }
            position = next;
        }
    }
}
