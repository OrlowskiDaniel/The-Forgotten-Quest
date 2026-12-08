using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A foreground sprite (tree trunk, bush, wall of vines) that turns see-through while the player is
/// behind it, so passages hidden behind trees can be found. RevealSize = the area (centred on the
/// sprite) that counts as "behind".
/// </summary>
[GlobalClass]
public partial class FadeFoliage : Sprite2D
{
    [Export] public Vector2 RevealSize { get; set; } = new(64, 96);
    [Export(PropertyHint.Range, "0,1")] public float HiddenAlpha { get; set; } = 0.3f;
    /// <summary>Shown the first time the player finds what is behind (empty = nothing).</summary>
    [Export] public string FoundMessage { get; set; } = "";

    private Tween _tween;
    private bool _found;

    public override void _Ready()
    {
        var area = new Area2D { CollisionLayer = 0, CollisionMask = CollisionLayers.Player, Monitorable = false };
        Vector2 centre = Centered ? Offset : Offset + (Texture?.GetSize() ?? Vector2.Zero) * 0.5f;
        area.AddChild(new CollisionShape2D { Position = centre, Shape = new RectangleShape2D { Size = RevealSize } });
        AddChild(area);
        area.BodyEntered += body =>
        {
            if (body is not Player)
                return;
            FadeTo(HiddenAlpha);
            if (!_found && !string.IsNullOrEmpty(FoundMessage))
            {
                _found = true;
                Autoload.EventBus.Instance.EmitSignal(Autoload.EventBus.SignalName.NotificationRequested, FoundMessage);
            }
        };
        area.BodyExited += body =>
        {
            if (body is Player)
                FadeTo(1f);
        };
    }

    private void FadeTo(float alpha)
    {
        _tween?.Kill();
        _tween = CreateTween();
        _tween.TweenProperty(this, "modulate:a", alpha, 0.25);
    }
}
