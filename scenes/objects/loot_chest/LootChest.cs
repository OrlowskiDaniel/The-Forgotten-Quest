using Godot;
using Godot.Collections;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.UI;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A treasure chest with fixed loot: press interact to open it once and the items pop out as pickups.
/// With KeyItem set it is locked until the player carries that item (used up on opening).
/// Stays open after a reload (story flag). Origin = bottom centre.
/// </summary>
[GlobalClass]
public partial class LootChest : Interactable
{
    [Export] public Texture2D ClosedTexture { get; set; }
    [Export] public Texture2D OpenTexture { get; set; }
    [Export] public Array<ItemData> Loot { get; set; } = new();
    [Export] public Array<int> LootCounts { get; set; } = new();
    /// <summary>Optional key (inventory item) needed to open it. It is used up.</summary>
    [Export] public ItemData KeyItem { get; set; }
    [Export] public string LockedMessage { get; set; } = "It's locked.";
    [Export] public AudioStream OpenSound { get; set; }
    [Export] public AudioStream LockedSound { get; set; }

    private StringName OpenedFlag => $"opened_{GetPath()}";

    private Sprite2D _sprite;
    private bool _open;

    public override void _Ready()
    {
        CollisionLayer = CollisionLayers.Interactables;
        CollisionMask = 0;
        Monitoring = false;
        float height = ClosedTexture?.GetHeight() ?? 32;
        _sprite = new Sprite2D
        {
            Texture = ClosedTexture,
            Centered = false,
            Offset = new Vector2(-(ClosedTexture?.GetWidth() ?? 32) * 0.5f, -height),
            TextureFilter = TextureFilterEnum.Nearest,
        };
        AddChild(_sprite);
        AddChild(new CollisionShape2D { Position = new Vector2(0, -12), Shape = new RectangleShape2D { Size = new Vector2(30, 24) } });
        var prompt = new InteractPrompt
        {
            ThemeTypeVariation = "PromptLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ZIndex = 5,
            OffsetLeft = -14,
            OffsetTop = -height - 12,
            OffsetRight = 14,
            OffsetBottom = -height,
        };
        AddChild(prompt);
        Prompt = prompt;
        base._Ready();
        Interacted += TryOpen;

        if (GameState.Instance.StoryFlags.Contains(OpenedFlag))
            ShowOpen();
    }

    private void TryOpen()
    {
        if (_open)
            return;
        GameState state = GameState.Instance;
        if (KeyItem != null)
        {
            if (state.Inventory.CountOf(KeyItem.Key) <= 0)
            {
                AudioManager.Instance.PlaySfx(LockedSound);
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, LockedMessage);
                return;
            }
            state.Inventory.Remove(KeyItem.Key, 1);
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Used the {KeyItem.DisplayName}");
        }
        state.StoryFlags.Add(OpenedFlag);
        ShowOpen();
        AudioManager.Instance.PlaySfx(OpenSound, false);
        SpillLoot();
    }

    private void ShowOpen()
    {
        _open = true;
        if (OpenTexture != null)
            _sprite.Texture = OpenTexture;
        Enabled = false;
        SetFocused(false);
    }

    private void SpillLoot()
    {
        Node parent = SceneManager.Instance.CurrentLevel ?? GetParent();
        for (int i = 0; i < Loot.Count; i++)
        {
            if (Loot[i] == null)
                continue;
            int count = i < LootCounts.Count ? Mathf.Max(1, LootCounts[i]) : 1;
            // Fan the items out to both sides of the chest.
            float side = (i % 2 == 0 ? 1 : -1) * (12 + 10 * (i / 2));
            Pickup.Spawn(parent, Loot[i], count, GlobalPosition + new Vector2(side, 0), GlobalPosition + new Vector2(0, -18), 0.5f);
        }
    }
}
