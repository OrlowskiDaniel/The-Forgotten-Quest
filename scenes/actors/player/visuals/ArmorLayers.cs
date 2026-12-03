using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Actors;

/// <summary>
/// Draws worn armour on the player: one AnimatedSprite2D per ArmorSlot, stacked over the body and
/// kept on the body's animation, frame, flip and position. Armour art must use the same animation
/// names and frame counts as player_frames.tres (PixelLab character_equipment exports do).
/// </summary>
public partial class ArmorLayers : Node2D
{
    [Export] public AnimatedSprite2D Body { get; set; }

    private readonly Dictionary<ArmorSlot, AnimatedSprite2D> _layers = new();

    public override void _Ready()
    {
        // Enum order = draw order (feet first, head last).
        foreach (ArmorSlot slot in System.Enum.GetValues<ArmorSlot>())
        {
            var layer = new AnimatedSprite2D { Name = slot.ToString(), Visible = false, TextureFilter = TextureFilterEnum.Nearest };
            AddChild(layer);
            _layers[slot] = layer;
        }
        EventBus.Instance.EquipmentChanged += OnEquipmentChanged;
        foreach (ArmorSlot slot in _layers.Keys)
            OnEquipmentChanged((int)slot);
    }

    public override void _ExitTree() => EventBus.Instance.EquipmentChanged -= OnEquipmentChanged;

    public override void _Process(double delta)
    {
        if (Body == null)
            return;
        foreach (AnimatedSprite2D layer in _layers.Values)
        {
            if (layer.SpriteFrames == null)
                continue;
            bool has = layer.SpriteFrames.HasAnimation(Body.Animation);
            layer.Visible = has && Body.Visible;
            if (!has)
                continue;
            if (layer.Animation != Body.Animation)
                layer.Animation = Body.Animation;
            layer.Frame = Mathf.Min(Body.Frame, layer.SpriteFrames.GetFrameCount(Body.Animation) - 1);
            layer.Position = Body.Position;
            layer.Offset = Body.Offset;
            layer.FlipH = Body.FlipH;
            layer.Modulate = Body.Modulate;
        }
    }

    private void OnEquipmentChanged(int slot)
    {
        if (!_layers.TryGetValue((ArmorSlot)slot, out AnimatedSprite2D layer))
            return;
        layer.SpriteFrames = GameState.Instance.Equipment.Get((ArmorSlot)slot)?.Frames;
        layer.Visible = layer.SpriteFrames != null;
    }
}
