using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.UI;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A solid door or gate that blocks the way until it is opened:
///   - KeyItem: press interact while carrying the key (used up),
///   - RequiredFlag: opens by itself as soon as that story flag is set (a quest's RewardFlag, a boss).
/// Stays open after a reload. Origin = bottom centre; Size = the blocking part.
/// </summary>
[GlobalClass]
public partial class LockedGate : StaticBody2D
{
    [Export] public Texture2D ClosedTexture { get; set; }
    /// <summary>Drawn once open. Empty = the gate disappears.</summary>
    [Export] public Texture2D OpenTexture { get; set; }
    [Export] public Vector2 Size { get; set; } = new(24, 64);
    [Export] public ItemData KeyItem { get; set; }
    [Export] public StringName RequiredFlag { get; set; } = "";
    /// <summary>Shown when the player tries it while it is still shut.</summary>
    [Export] public DialogueData LockedDialogue { get; set; }
    [Export] public string LockedMessage { get; set; } = "It won't budge.";
    [Export] public string OpenMessage { get; set; } = "";
    [Export] public AudioStream OpenSound { get; set; }
    [Export] public AudioStream LockedSound { get; set; }

    private StringName OpenFlag => $"gate_open_{GetPath()}";

    private Sprite2D _sprite;
    private CollisionShape2D _shape;
    private Interactable _interactable;
    private bool _open;

    public override void _Ready()
    {
        CollisionLayer = CollisionLayers.World;
        CollisionMask = 0;
        _shape = new CollisionShape2D { Position = new Vector2(0, -Size.Y * 0.5f), Shape = new RectangleShape2D { Size = Size } };
        AddChild(_shape);
        if (ClosedTexture != null)
        {
            _sprite = new Sprite2D
            {
                Texture = ClosedTexture,
                Centered = false,
                Offset = new Vector2(-ClosedTexture.GetWidth() * 0.5f, -ClosedTexture.GetHeight()),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            AddChild(_sprite);
        }

        var prompt = new InteractPrompt
        {
            ThemeTypeVariation = "PromptLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ZIndex = 5,
            OffsetLeft = -14,
            OffsetTop = -Size.Y - 14,
            OffsetRight = 14,
            OffsetBottom = -Size.Y - 2,
        };
        AddChild(prompt);
        _interactable = new Interactable
        {
            CollisionLayer = CollisionLayers.Interactables,
            CollisionMask = 0,
            Monitoring = false,
            Prompt = prompt,
        };
        _interactable.AddChild(new CollisionShape2D
        {
            Position = new Vector2(0, -Size.Y * 0.5f),
            Shape = new RectangleShape2D { Size = Size + new Vector2(28, 0) },
        });
        _interactable.Interacted += TryOpen;
        AddChild(_interactable);

        GameState state = GameState.Instance;
        if (state.StoryFlags.Contains(OpenFlag) || !RequiredFlag.IsEmpty && state.StoryFlags.Contains(RequiredFlag))
            SetOpen(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Flag gates open the moment their flag appears (quest handed in, boss down).
        if (!_open && !RequiredFlag.IsEmpty && GameState.Instance.StoryFlags.Contains(RequiredFlag))
            Open();
    }

    private void TryOpen()
    {
        if (_open)
            return;
        GameState state = GameState.Instance;
        if (KeyItem != null && state.Inventory.CountOf(KeyItem.Key) > 0)
        {
            state.Inventory.Remove(KeyItem.Key, 1);
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Used the {KeyItem.DisplayName}");
            Open();
            return;
        }
        AudioManager.Instance.PlaySfx(LockedSound);
        if (LockedDialogue != null)
            EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, LockedDialogue);
        else if (!string.IsNullOrEmpty(LockedMessage))
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, LockedMessage);
    }

    private void Open()
    {
        GameState.Instance.StoryFlags.Add(OpenFlag);
        AudioManager.Instance.PlaySfx(OpenSound, false);
        if (!string.IsNullOrEmpty(OpenMessage))
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, OpenMessage);
        SetOpen(true);
    }

    private void SetOpen(bool animate)
    {
        _open = true;
        _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
        _interactable.Enabled = false;
        _interactable.SetFocused(false);
        if (_sprite == null)
            return;
        if (OpenTexture != null)
        {
            _sprite.Texture = OpenTexture;
            return;
        }
        if (!animate)
        {
            _sprite.Visible = false;
            return;
        }
        // No open picture: the gate sinks into the ground and fades.
        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(_sprite, "position:y", Size.Y, 1.0).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(_sprite, "modulate:a", 0f, 1.0);
    }
}
