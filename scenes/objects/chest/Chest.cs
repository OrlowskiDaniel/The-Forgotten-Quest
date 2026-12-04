using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;
using TheForgottenQuest.Levels;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A chest the player placed. Press interact to open it: the inventory screen shows its 27 slots
/// above the player's inventory. Its contents live in GameState.Chests under PlacedId, so they
/// survive respawns. An empty chest can be picked up again from the chest screen.
/// </summary>
public partial class Chest : Node2D, IPlaced
{
    /// <summary>Given back when the chest is picked up.</summary>
    [Export] public PlaceableData Item { get; set; }
    [Export] public AudioStream OpenSound { get; set; }

    public string PlacedId { get; set; } = "";
    public ChestStorage Storage => GameState.Instance.GetChest(PlacedId);

    private Node2D _sprite;

    public override void _Ready()
    {
        if (string.IsNullOrEmpty(PlacedId))
            PlacedId = $"{SceneFilePath}:{GetPath()}"; // a chest put in a level by hand
        _sprite = GetNode<Node2D>("Sprite");
        GetNode<Interactable>("Interactable").Interacted += Open;
        // Small drop-in when it appears.
        _sprite.Scale = new Vector2(1.2f, 0.8f);
        CreateTween().TweenProperty(_sprite, "scale", Vector2.One, 0.2).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    public void Open()
    {
        AudioManager.Instance.PlaySfx(OpenSound);
        Tween tween = CreateTween();
        tween.TweenProperty(_sprite, "scale", new Vector2(1.1f, 0.9f), 0.06);
        tween.TweenProperty(_sprite, "scale", Vector2.One, 0.12);
        EventBus.Instance.EmitSignal(EventBus.SignalName.ChestOpened, this);
    }

    /// <summary>Back into the inventory (only when empty). Returns false if it can't.</summary>
    public bool PickUp()
    {
        if (!Storage.IsEmpty || Item == null)
            return false;
        if (GameState.Instance.Inventory.Add(Item) > 0)
        {
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Inventory full");
            return false;
        }
        Level.Unplace(this, PlacedId);
        return true;
    }
}
