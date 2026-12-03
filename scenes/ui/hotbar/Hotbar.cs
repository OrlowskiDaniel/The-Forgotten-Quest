using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Items;

namespace TheForgottenQuest.UI;

/// <summary>
/// The 9 hotbar slots at the bottom of the screen (inventory slots 0-8). Keys 1-9 / mouse wheel
/// select a slot (handled by the Player); clicking a slot selects it too. Shows the item's name for a
/// moment when the selection changes. Reads GameState.Inventory, listens to the EventBus.
/// </summary>
public partial class Hotbar : Control
{
    [Export] public int SlotSize { get; set; } = 22;
    [Export] public int SlotSpacing { get; set; } = 2;
    [Export] public int IconMaxSize { get; set; } = 16;
    [Export] public float NameShowSeconds { get; set; } = 1.5f;

    [ExportGroup("Colours")]
    [Export] public Color SlotColor { get; set; } = new("2e222fd9");
    [Export] public Color BorderColor { get; set; } = new("694f62");
    [Export] public Color SelectedBorderColor { get; set; } = new("f9c22b");
    [Export] public Color NumberColor { get; set; } = new("c7dcd0");

    private readonly Panel[] _slots = new Panel[PlayerInventory.HotbarSize];
    private readonly TextureRect[] _icons = new TextureRect[PlayerInventory.HotbarSize];
    private readonly Label[] _counts = new Label[PlayerInventory.HotbarSize];
    private StyleBoxFlat _normalStyle;
    private StyleBoxFlat _selectedStyle;
    private Label _itemName;
    private Tween _nameTween;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _normalStyle = MakeStyle(BorderColor);
        _selectedStyle = MakeStyle(SelectedBorderColor);
        BuildSlots();

        EventBus.Instance.InventoryChanged += Refresh;
        EventBus.Instance.HotbarSelectionChanged += OnSelectionChanged;
        Refresh();
    }

    public override void _ExitTree()
    {
        EventBus.Instance.InventoryChanged -= Refresh;
        EventBus.Instance.HotbarSelectionChanged -= OnSelectionChanged;
    }

    public void Refresh()
    {
        PlayerInventory inventory = GameState.Instance.Inventory;
        for (int i = 0; i < _slots.Length; i++)
        {
            ItemStack stack = inventory.GetSlot(i);
            _icons[i].Texture = stack?.Item.Icon;
            _counts[i].Text = stack is { Count: > 1 } ? stack.Count.ToString() : "";
            _slots[i].AddThemeStyleboxOverride("panel", i == inventory.SelectedSlot ? _selectedStyle : _normalStyle);
        }
    }

    private void OnSelectionChanged(int slot)
    {
        Refresh();
        string name = GameState.Instance.Inventory.SelectedItem?.DisplayName ?? "";
        _itemName.Text = name;
        _nameTween?.Kill();
        _itemName.Modulate = Colors.White;
        if (name.Length == 0)
            return;
        _nameTween = CreateTween();
        _nameTween.TweenInterval(NameShowSeconds);
        _nameTween.TweenProperty(_itemName, "modulate:a", 0f, 0.4);
    }

    private void BuildSlots()
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", SlotSpacing);
        AddChild(row);

        for (int i = 0; i < _slots.Length; i++)
        {
            int index = i;
            var slot = new Panel { CustomMinimumSize = new Vector2(SlotSize, SlotSize), MouseFilter = MouseFilterEnum.Stop };
            slot.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    GameState.Instance.Inventory.Select(index);
            };

            var icon = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = TextureFilterEnum.Nearest,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            int inset = (SlotSize - IconMaxSize) / 2;
            icon.SetAnchorsPreset(LayoutPreset.FullRect);
            icon.OffsetLeft = inset;
            icon.OffsetTop = inset;
            icon.OffsetRight = -inset;
            icon.OffsetBottom = -inset;
            slot.AddChild(icon);

            var number = new Label { Text = (i + 1).ToString(), Position = new Vector2(2, -3), MouseFilter = MouseFilterEnum.Ignore };
            number.AddThemeColorOverride("font_color", NumberColor);
            number.AddThemeConstantOverride("outline_size", 2);
            number.AddThemeColorOverride("font_outline_color", Colors.Black);
            slot.AddChild(number);

            var count = new Label { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
            count.SetAnchorsPreset(LayoutPreset.BottomRight);
            count.Position = new Vector2(SlotSize - 14, SlotSize - 13);
            count.Size = new Vector2(12, 12);
            count.AddThemeConstantOverride("outline_size", 2);
            count.AddThemeColorOverride("font_outline_color", Colors.Black);
            slot.AddChild(count);

            row.AddChild(slot);
            _slots[i] = slot;
            _icons[i] = icon;
            _counts[i] = count;
        }

        float width = _slots.Length * SlotSize + (_slots.Length - 1) * SlotSpacing;
        CustomMinimumSize = new Vector2(width, SlotSize);
        Size = CustomMinimumSize;

        _itemName = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(0, -16),
            Size = new Vector2(width, 14),
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        _itemName.AddThemeConstantOverride("outline_size", 3);
        _itemName.AddThemeColorOverride("font_outline_color", Colors.Black);
        AddChild(_itemName);
    }

    private StyleBoxFlat MakeStyle(Color border)
    {
        var style = new StyleBoxFlat { BgColor = SlotColor, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(2);
        return style;
    }
}
