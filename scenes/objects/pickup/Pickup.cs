using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>
/// Walk-over pickup for an inventory item (Item set: weapon, tool, armour, material) or a story item
/// (ItemId set: castle key, clues; these don't take a slot). Stays collected after
/// a level reload thanks to a story flag. Layer: interactables, mask: player.
/// </summary>
public partial class Pickup : Area2D
{
    [Export] public ItemData Item { get; set; }
    [Export(PropertyHint.Range, "1,999")] public int Count { get; set; } = 1;
    [Export] public StringName ItemId { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public AudioStream PickupSound { get; set; }
    [Export] public float BobHeight { get; set; } = 3f;
    [Export] public float BobSpeed { get; set; } = 3f;

    private Node2D _visual;
    private double _time;
    private bool _collected;

    private StringName CollectedFlag => $"picked_{GetPath()}";

    public override void _Ready()
    {
        if (GameState.Instance.StoryFlags.Contains(CollectedFlag))
        {
            QueueFree();
            return;
        }
        _visual = GetNode<Node2D>("Sprite");
        // Generic pickup scene: the sprite shows the item's icon when none is set.
        if (_visual is Sprite2D sprite && sprite.Texture == null && Item?.Icon != null)
            sprite.Texture = Item.Icon;
        BodyEntered += OnBodyEntered;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _visual.Position = new Vector2(0, Mathf.Round(Mathf.Sin((float)_time * BobSpeed) * BobHeight));
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_collected)
            return;
        _collected = true;

        GameState state = GameState.Instance;
        state.StoryFlags.Add(CollectedFlag);
        bool worn = false;
        if (Item is ArmorData armor && state.Equipment.Get(armor.Slot) == null)
        {
            state.Equipment.Equip(armor); // empty slot: put it on straight away
            worn = true;
        }
        else if (Item != null)
            state.Inventory.Add(Item, Count);
        if (!string.IsNullOrEmpty(ItemId))
            state.AddItem(ItemId);

        string name = !string.IsNullOrEmpty(DisplayName) ? DisplayName : Item?.DisplayName ?? ItemId.ToString();
        if (Item != null && Count > 1)
            name = $"{Count}x {name}";
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, worn ? $"Equipped {name}!" : $"Got {name}!");
        AudioManager.Instance.PlaySfx(PickupSound, false);

        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(_visual, "position:y", -16f, 0.25);
        tween.TweenProperty(this, "modulate:a", 0f, 0.25);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
