using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>
/// Walk-over pickup for an inventory item (Item set: weapon, tool, armour, material, food) or a story
/// item (ItemId set: castle key, clues; these don't take a slot). Placed pickups stay collected after
/// a level reload thanks to a story flag; dropped ones (trees, enemies) use Spawn and aren't saved.
/// When the inventory is full the pickup stays (with whatever didn't fit). Layer: none, mask: player.
/// </summary>
public partial class Pickup : Area2D
{
    private const string ScenePath = "res://scenes/objects/pickup/item_pickup.tscn";

    [Export] public ItemData Item { get; set; }
    [Export(PropertyHint.Range, "1,999")] public int Count { get; set; } = 1;
    [Export] public StringName ItemId { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    /// <summary>Sprite for a story item (ItemId) pickup; inventory items use Item.Icon.</summary>
    [Export] public Texture2D Icon { get; set; }
    [Export] public AudioStream PickupSound { get; set; }
    [Export] public float BobHeight { get; set; } = 3f;
    [Export] public float BobSpeed { get; set; } = 3f;
    /// <summary>Remember (story flag) that this pickup was taken, so it doesn't come back. Off for drops.</summary>
    [Export] public bool Persistent { get; set; } = true;
    /// <summary>Can't be picked up for this long after appearing (so drops can be seen flying out).</summary>
    [Export] public float PickupDelay { get; set; }

    private Node2D _visual;
    private double _time;
    private double _delayLeft;
    private double _fullCooldown;
    private bool _collected;

    private StringName CollectedFlag => $"picked_{GetPath()}";

    /// <summary>Drops an item into the world at a position, popping out with a little hop.</summary>
    public static Pickup Spawn(Node parent, ItemData item, int count, Vector2 globalPosition, Vector2 popFrom,
        float pickupDelay = 0.45f)
    {
        var pickup = GD.Load<PackedScene>(ScenePath).Instantiate<Pickup>();
        pickup.Item = item;
        pickup.Count = count;
        pickup.Persistent = false;
        pickup.PickupDelay = pickupDelay;
        parent.AddChild(pickup);
        pickup.GlobalPosition = popFrom;

        Tween tween = pickup.CreateTween().SetParallel();
        tween.TweenProperty(pickup, "global_position:x", globalPosition.X, 0.45);
        tween.TweenProperty(pickup, "global_position:y", globalPosition.Y, 0.45)
            .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        return pickup;
    }

    public override void _Ready()
    {
        if (Persistent && GameState.Instance.StoryFlags.Contains(CollectedFlag))
        {
            QueueFree();
            return;
        }
        _visual = GetNode<Node2D>("Sprite");
        // Generic pickup scene: the sprite shows the item's icon when none is set.
        if (_visual is Sprite2D sprite && sprite.Texture == null && (Item?.Icon ?? Icon) is { } icon)
            sprite.Texture = icon;
        _delayLeft = PickupDelay;
        _time = GD.Randf() * 5f; // drops next to each other don't bob in sync
    }

    public override void _Process(double delta)
    {
        if (_collected)
            return;
        _time += delta;
        _visual.Position = new Vector2(0, Mathf.Round(Mathf.Sin((float)_time * BobSpeed) * BobHeight));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_collected)
            return;
        if (_delayLeft > 0)
        {
            _delayLeft -= delta;
            return;
        }
        if (_fullCooldown > 0)
        {
            _fullCooldown -= delta;
            return;
        }
        // Polling (not BodyEntered) so a player already standing here still picks it up after the delay.
        foreach (Node2D body in GetOverlappingBodies())
        {
            if (body is Player)
            {
                TryCollect();
                return;
            }
        }
    }

    private void TryCollect()
    {
        GameState state = GameState.Instance;
        string name = !string.IsNullOrEmpty(DisplayName) ? DisplayName : Item?.DisplayName ?? ItemId.ToString();

        bool worn = false;
        int taken = Count;
        if (Item is ArmorData armor && state.Equipment.Get(armor.Slot) == null)
        {
            state.Equipment.Equip(armor); // empty slot: put it on straight away
            worn = true;
        }
        else if (Item != null)
        {
            int left = state.Inventory.Add(Item, Count);
            taken = Count - left;
            if (left > 0)
            {
                Count = left;
                _fullCooldown = 1.5;
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Inventory full");
                if (taken == 0)
                    return;
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Got {taken}x {name} (inventory full)");
                AudioManager.Instance.PlaySfx(PickupSound, false);
                return;
            }
        }

        _collected = true;
        if (Persistent)
            state.StoryFlags.Add(CollectedFlag);
        if (!string.IsNullOrEmpty(ItemId))
            state.AddItem(ItemId);

        if (Item != null && taken > 1)
            name = $"{taken}x {name}";
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, worn ? $"Equipped {name}!" : $"Got {name}!");
        AudioManager.Instance.PlaySfx(PickupSound, false);

        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(_visual, "position:y", -16f, 0.25);
        tween.TweenProperty(this, "modulate:a", 0f, 0.25);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
