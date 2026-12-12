using System.Collections.Generic;
using System.Text;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;
using TheForgottenQuest.Objects;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Minecraft-style inventory (Tab / I). Top: worn armour + character stats, or a chest's 27 slots
/// when opened from a chest. Below: the backpack (3 rows) and the hotbar.
///   Left click        pick up / put down / swap / merge a stack
///   Right click       pick up half a stack, or put down one item
///                     (chest open: move the whole stack between chest and inventory)
///   Shift + click     move the stack to the other part (hotbar ↔ backpack, inventory ↔ chest, wear armour)
///   1-9 over a slot   swap it with that hotbar slot
///   Click outside     drop the held stack on the ground
/// Whatever is still held when the screen closes goes back into the inventory (or on the ground).
/// Built in code so it follows Hotbar's look; the scene file only holds this script.
/// </summary>
public partial class InventoryScreen : MenuScreen
{
    [Export] public int SlotSize { get; set; } = 22;
    [Export] public int SlotSpacing { get; set; } = 2;
    [Export] public int IconMaxSize { get; set; } = 16;
    [Export] public AudioStream PickSound { get; set; }
    [Export] public AudioStream DropSound { get; set; }

    [ExportGroup("Colours")]
    [Export] public Color SlotColor { get; set; } = new("2e222fd9");
    [Export] public Color BorderColor { get; set; } = new("694f62");
    [Export] public Color HoverBorderColor { get; set; } = new("fbb954");
    [Export] public Color SelectedBorderColor { get; set; } = new("f9c22b");
    [Export] public Color ArmorSlotColor { get; set; } = new("3e3546d9");
    [Export] public Color DimColor { get; set; } = new(0, 0, 0, 0.55f);
    [Export] public Color LockedSlotColor { get; set; } = new("1a141cd9");

    protected override StringName ToggleAction => InputActions.Inventory;

    /// <summary>One slot on screen: either a container slot or an armour slot.</summary>
    private sealed class SlotView
    {
        public Panel Panel;
        public TextureRect Icon;
        public Label Count;
        public Label Placeholder;
        public ISlotContainer Container;
        public int Index;
        public ArmorSlot? Armor;
    }

    private readonly List<SlotView> _views = new();
    private readonly List<SlotView> _chestViews = new();
    private StyleBoxFlat _normalStyle;
    private StyleBoxFlat _hoverStyle;
    private StyleBoxFlat _selectedStyle;
    private StyleBoxFlat _armorStyle;
    private StyleBoxFlat _lockedStyle;
    private Label _backpackLabel;

    private Label _title;
    private Control _equipmentSection;
    private Control _chestSection;
    private Label _stats;
    private Button _takeChestButton;
    private PanelContainer _tooltip;
    private Label _tooltipText;
    private Control _cursor;
    private TextureRect _cursorIcon;
    private Label _cursorCount;

    private ItemStack _held;
    private SlotView _hovered;
    private Chest _chest;
    private Label _hint;
    private const string InventoryHint = "Click: take / put    Right click: half / one\nShift+click: move    1-9: swap with hotbar";
    private const string ChestHint = "Click: take / put    Right click: move to chest / inventory\nShift+click: move    1-9: swap with hotbar";

    private PlayerInventory Inventory => GameState.Instance.Inventory;

    public override void _Ready()
    {
        base._Ready();
        _normalStyle = MakeSlotStyle(SlotColor, BorderColor);
        _hoverStyle = MakeSlotStyle(SlotColor, HoverBorderColor);
        _selectedStyle = MakeSlotStyle(SlotColor, SelectedBorderColor);
        _armorStyle = MakeSlotStyle(ArmorSlotColor, BorderColor);
        _lockedStyle = MakeSlotStyle(LockedSlotColor, new Color(BorderColor, 0.4f));
        Build();

        EventBus.Instance.InventoryChanged += RefreshIfOpen;
        EventBus.Instance.EquipmentChanged += OnEquipmentChanged;
        EventBus.Instance.ChestOpened += OnChestOpened;
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        EventBus.Instance.InventoryChanged -= RefreshIfOpen;
        EventBus.Instance.EquipmentChanged -= OnEquipmentChanged;
        EventBus.Instance.ChestOpened -= OnChestOpened;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        Vector2 mouse = GetLocalMousePosition();
        _cursor.Position = (mouse - _cursor.Size / 2f).Floor();
        // Tooltip next to the mouse, kept on screen.
        if (_tooltip.Visible)
        {
            Vector2 at = mouse + new Vector2(10, 10);
            Vector2 size = _tooltip.GetCombinedMinimumSize();
            at.X = Mathf.Min(at.X, Size.X - size.X - 2);
            at.Y = Mathf.Min(at.Y, Size.Y - size.Y - 2);
            _tooltip.Position = at.Floor();
            _tooltip.Size = size;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Number keys over a slot: swap with that hotbar slot.
        if (Visible && _hovered != null && _hovered.Container != null && @event is InputEventKey { Pressed: true, Echo: false })
        {
            for (int i = 0; i < InputActions.WeaponSlots.Length; i++)
            {
                if (!@event.IsActionPressed(InputActions.WeaponSlots[i]))
                    continue;
                SwapWithHotbar(_hovered, i);
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        base._UnhandledInput(@event);
    }

    // ---------- Open / close ----------

    private void OnChestOpened(Node2D chest)
    {
        if (chest is not Chest c || !CanOpenNow())
            return;
        _chest = c;
        Open();
    }

    protected override void OnOpened()
    {
        bool chestMode = _chest != null;
        _title.Text = chestMode ? "Chest" : "Inventory";
        _equipmentSection.Visible = !chestMode;
        _chestSection.Visible = chestMode;
        _hint.Text = chestMode ? ChestHint : InventoryHint;
        foreach (SlotView view in _chestViews)
            view.Container = _chest?.Storage;
        _tooltip.Hide();
        _hovered = null;
        Refresh();
    }

    protected override void OnClosing()
    {
        ReturnHeld();
        _chest = null;
        _tooltip.Hide();
    }

    // ---------- Clicks ----------

    private void OnSlotInput(SlotView view, InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } mouse)
            return;
        if (mouse.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
            return;
        AcceptEvent();
        if (IsLocked(view))
        {
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "You need a backpack to use these slots");
            return;
        }

        if (view.Armor is { } armorSlot)
            ClickArmor(armorSlot, mouse.ShiftPressed);
        else if (mouse.ShiftPressed && _held == null)
            QuickMove(view);
        // With a chest open, right click sends the stack across: chest -> inventory, inventory -> chest.
        else if (_chest != null && mouse.ButtonIndex == MouseButton.Right && _held == null)
            QuickMove(view);
        else if (mouse.ButtonIndex == MouseButton.Left)
            LeftClick(view);
        else
            RightClick(view);
        Refresh();
        ShowTooltip(view);
    }

    private void LeftClick(SlotView view)
    {
        ItemStack slot = view.Container.GetSlot(view.Index);
        if (_held == null)
        {
            if (slot == null)
                return;
            _held = slot;
            view.Container.SetSlot(view.Index, null);
            AudioManager.Instance.PlaySfx(PickSound);
        }
        else if (slot == null)
        {
            view.Container.SetSlot(view.Index, _held);
            _held = null;
            AudioManager.Instance.PlaySfx(DropSound);
        }
        else if (slot.CanStackWith(_held))
        {
            int moved = Mathf.Min(_held.Count, slot.SpaceLeft);
            slot.Count += moved;
            _held.Count -= moved;
            view.Container.SetSlot(view.Index, slot);
            if (_held.Count <= 0)
                _held = null;
            AudioManager.Instance.PlaySfx(DropSound);
        }
        else
        {
            view.Container.SetSlot(view.Index, _held);
            _held = slot;
            AudioManager.Instance.PlaySfx(PickSound);
        }
    }

    private void RightClick(SlotView view)
    {
        ItemStack slot = view.Container.GetSlot(view.Index);
        if (_held == null)
        {
            if (slot == null)
                return;
            int take = (slot.Count + 1) / 2;
            _held = new ItemStack(slot.Item, take);
            slot.Count -= take;
            view.Container.SetSlot(view.Index, slot.Count > 0 ? slot : null);
            AudioManager.Instance.PlaySfx(PickSound);
            return;
        }
        if (slot == null)
            view.Container.SetSlot(view.Index, new ItemStack(_held.Item, 1));
        else if (slot.CanStackWith(_held) && slot.SpaceLeft > 0)
        {
            slot.Count++;
            view.Container.SetSlot(view.Index, slot);
        }
        else
            return;
        _held.Count--;
        if (_held.Count <= 0)
            _held = null;
        AudioManager.Instance.PlaySfx(DropSound);
    }

    /// <summary>Shift-click: send the whole stack to the other part of the screen.</summary>
    private void QuickMove(SlotView view)
    {
        ItemStack stack = view.Container.GetSlot(view.Index);
        if (stack == null)
            return;

        // Armour from the inventory goes straight on (if that slot is free).
        if (_chest == null && view.Container == Inventory && stack.Item is ArmorData armor
            && GameState.Instance.Equipment.Get(armor.Slot) == null)
        {
            view.Container.SetSlot(view.Index, null);
            GameState.Instance.Equipment.Equip(armor);
            AudioManager.Instance.PlaySfx(DropSound);
            return;
        }

        view.Container.SetSlot(view.Index, null);
        int left;
        if (_chest != null)
            left = view.Container == Inventory ? _chest.Storage.Add(stack.Item, stack.Count) : Inventory.Add(stack.Item, stack.Count);
        else
            left = Inventory.AddInto(stack.Item, stack.Count, hotbar: view.Index >= PlayerInventory.HotbarSize);

        if (left > 0)
        {
            // Didn't all fit: the rest stays where it was (the slot may have been refilled meanwhile).
            ItemStack now = view.Container.GetSlot(view.Index);
            if (now == null)
                view.Container.SetSlot(view.Index, new ItemStack(stack.Item, left));
            else
                Inventory.Add(stack.Item, left);
        }
        AudioManager.Instance.PlaySfx(DropSound);
    }

    private void ClickArmor(ArmorSlot armorSlot, bool shift)
    {
        PlayerEquipment equipment = GameState.Instance.Equipment;
        ArmorData worn = equipment.Get(armorSlot);
        if (_held == null)
        {
            if (worn == null)
                return;
            equipment.Unequip(armorSlot);
            if (shift)
            {
                if (Inventory.Add(worn) > 0)
                    equipment.Equip(worn); // no room: keep it on
            }
            else
                _held = new ItemStack(worn, 1);
            AudioManager.Instance.PlaySfx(PickSound);
            return;
        }
        if (_held.Item is not ArmorData armor || armor.Slot != armorSlot || _held.Count != 1)
        {
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested,
                _held.Item is ArmorData ? $"That goes in the {((ArmorData)_held.Item).Slot.ToString().ToLower()} slot" : "Only armour can be worn");
            return;
        }
        ArmorData old = equipment.Equip(armor);
        _held = old != null ? new ItemStack(old, 1) : null;
        AudioManager.Instance.PlaySfx(DropSound);
    }

    private void SwapWithHotbar(SlotView view, int hotbarIndex)
    {
        if (view.Container == Inventory && view.Index == hotbarIndex || IsLocked(view))
            return;
        ItemStack a = view.Container.GetSlot(view.Index);
        ItemStack b = Inventory.GetSlot(hotbarIndex);
        view.Container.SetSlot(view.Index, b);
        Inventory.SetSlot(hotbarIndex, a);
        AudioManager.Instance.PlaySfx(DropSound);
        Refresh();
    }

    private void OnBackgroundInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } mouse || _held == null)
            return;
        // Right click outside drops one, left click the whole stack.
        if (mouse.ButtonIndex == MouseButton.Left)
        {
            DropInWorld(_held);
            _held = null;
        }
        else if (mouse.ButtonIndex == MouseButton.Right)
        {
            DropInWorld(new ItemStack(_held.Item, 1));
            _held.Count--;
            if (_held.Count <= 0)
                _held = null;
        }
        Refresh();
    }

    private void ReturnHeld()
    {
        if (_held == null)
            return;
        int left = Inventory.Add(_held.Item, _held.Count);
        if (left > 0)
            DropInWorld(new ItemStack(_held.Item, left));
        _held = null;
    }

    private void DropInWorld(ItemStack stack)
    {
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Actors.Player player || SceneManager.Instance.CurrentLevel == null)
            return;
        Vector2 at = player.GlobalPosition + new Vector2(player.Facing * 28, 0);
        // Longer pickup delay so the player doesn't grab it straight back.
        Pickup.Spawn(SceneManager.Instance.CurrentLevel, stack.Item, stack.Count, at, player.GlobalPosition + new Vector2(0, -20), 1.5f);
        AudioManager.Instance.PlaySfx(DropSound);
    }

    private void OnTakeChestPressed()
    {
        if (_chest == null)
            return;
        Chest chest = _chest;
        if (chest.PickUp())
            Close();
    }

    // ---------- Drawing ----------

    private void RefreshIfOpen()
    {
        if (Visible)
            Refresh();
    }

    private void OnEquipmentChanged(int slot) => RefreshIfOpen();

    /// <summary>A backpack slot while the player has no backpack yet.</summary>
    private bool IsLocked(SlotView view) => view.Container == Inventory && !Inventory.IsSlotUsable(view.Index);

    private void Refresh()
    {
        foreach (SlotView view in _views)
        {
            if (view.Armor is { } armorSlot)
            {
                ArmorData worn = GameState.Instance.Equipment.Get(armorSlot);
                view.Icon.Texture = worn?.Icon;
                view.Placeholder.Visible = worn == null;
                view.Count.Text = "";
                view.Panel.AddThemeStyleboxOverride("panel", view == _hovered ? _hoverStyle : _armorStyle);
                continue;
            }
            ItemStack stack = view.Container?.GetSlot(view.Index);
            view.Icon.Texture = stack?.Item.Icon;
            view.Count.Text = stack is { Count: > 1 } ? stack.Count.ToString() : "";
            bool selected = view.Container == Inventory && view.Index == Inventory.SelectedSlot;
            view.Panel.AddThemeStyleboxOverride("panel", IsLocked(view) ? _lockedStyle
                : view == _hovered ? _hoverStyle : selected ? _selectedStyle : _normalStyle);
        }

        _cursor.Visible = _held != null;
        _cursorIcon.Texture = _held?.Item.Icon;
        _cursorCount.Text = _held is { Count: > 1 } ? _held.Count.ToString() : "";

        GameState state = GameState.Instance;
        _stats.Text = $"Level {state.Level}\nXP {state.Xp} / {state.XpToNextLevel}\nHealth {state.Health} / {state.MaxHealth}\n"
            + $"Defence {state.Equipment.TotalDefense}\nAttack +{state.DamageBonus}";
        _takeChestButton.Disabled = _chest == null || !_chest.Storage.IsEmpty;
        _backpackLabel.Text = Inventory.BackpackUnlocked ? "Backpack" : "Backpack (locked - you don't own a backpack yet)";
    }

    private void ShowTooltip(SlotView view)
    {
        ItemData item = view.Armor is { } armorSlot
            ? GameState.Instance.Equipment.Get(armorSlot)
            : view.Container?.GetSlot(view.Index)?.Item;
        if (item == null || _held != null)
        {
            _tooltip.Hide();
            if (view.Armor is { } empty && item == null && _held == null)
            {
                _tooltipText.Text = $"{empty} armour";
                _tooltip.Show();
            }
            return;
        }
        _tooltipText.Text = Describe(item);
        _tooltip.Show();
    }

    private static string Describe(ItemData item)
    {
        var text = new StringBuilder(item.DisplayName);
        switch (item)
        {
            case ToolData tool:
                text.Append($"\n{tool.Kind} - damage {tool.Damage}");
                break;
            case WeaponData weapon:
                text.Append($"\nDamage {weapon.Damage}");
                if (weapon.Element != WeaponElement.None)
                    text.Append($" + {weapon.Element.ToString().ToLower()}");
                break;
            case ArmorData armor:
                text.Append($"\n{armor.Slot} - defence {armor.Defense}");
                if (armor.SpecialText is { Length: > 0 } special)
                    text.Append('\n').Append(special);
                break;
            case ConsumableData food when food.HealAmount > 0:
                text.Append($"\nHeals {food.HealAmount}");
                break;
        }
        if (!string.IsNullOrEmpty(item.Description))
            text.Append('\n').Append(item.Description);
        if (item.Rarity != ItemRarity.Common)
            text.Append($"\n[{item.Rarity}]");
        if (item.SellValue > 0)
            text.Append($"\nSells for {item.SellValue} coins");
        return text.ToString();
    }

    // ---------- Building the layout ----------

    private void Build()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);

        var dim = new ColorRect { Color = DimColor, MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.GuiInput += OnBackgroundInput;
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        center.AddChild(panel);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 3);
        panel.AddChild(column);

        _title = MakeLabel("Inventory", "HeaderLabel");
        column.AddChild(_title);

        // Equipment + stats (inventory mode).
        var equipment = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        equipment.AddThemeConstantOverride("separation", 8);
        _equipmentSection = equipment;
        column.AddChild(equipment);
        var armorGrid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
        armorGrid.AddThemeConstantOverride("h_separation", SlotSpacing);
        armorGrid.AddThemeConstantOverride("v_separation", SlotSpacing);
        equipment.AddChild(armorGrid);
        foreach (ArmorSlot slot in new[] { ArmorSlot.Head, ArmorSlot.Shoulders, ArmorSlot.Body, ArmorSlot.Hands, ArmorSlot.Legs, ArmorSlot.Feet })
            armorGrid.AddChild(MakeSlot(new SlotView { Armor = slot }).Panel);
        _stats = MakeLabel("", "HintLabel");
        _stats.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        equipment.AddChild(_stats);

        // Chest (chest mode).
        var chest = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        chest.AddThemeConstantOverride("separation", 3);
        _chestSection = chest;
        column.AddChild(chest);
        var chestGrid = MakeGrid();
        chest.AddChild(chestGrid);
        for (int i = 0; i < ChestStorage.Size; i++)
        {
            SlotView view = MakeSlot(new SlotView { Index = i });
            _chestViews.Add(view);
            chestGrid.AddChild(view.Panel);
        }
        _takeChestButton = new Button { Text = "Pick up chest (when empty)", FocusMode = FocusModeEnum.None };
        _takeChestButton.Pressed += OnTakeChestPressed;
        chest.AddChild(_takeChestButton);

        // Backpack + hotbar.
        _backpackLabel = MakeLabel("Backpack", "HintLabel");
        column.AddChild(_backpackLabel);
        var backpack = MakeGrid();
        column.AddChild(backpack);
        for (int i = PlayerInventory.HotbarSize; i < PlayerInventory.Size; i++)
            backpack.AddChild(MakeSlot(new SlotView { Container = Inventory, Index = i }).Panel);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore });
        var hotbar = MakeGrid();
        column.AddChild(hotbar);
        for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            hotbar.AddChild(MakeSlot(new SlotView { Container = Inventory, Index = i }).Panel);

        _hint = MakeLabel(InventoryHint, "HintLabel");
        column.AddChild(_hint);

        // Tooltip and the stack on the mouse, above everything.
        _tooltip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false, ThemeTypeVariation = "QuestPanel", ZIndex = 10 };
        _tooltipText = MakeLabel("");
        _tooltipText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _tooltipText.CustomMinimumSize = new Vector2(140, 0);
        _tooltip.AddChild(_tooltipText);
        AddChild(_tooltip);

        _cursor = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(SlotSize, SlotSize), ZIndex = 11, Visible = false };
        _cursorIcon = MakeIcon();
        _cursor.AddChild(_cursorIcon);
        _cursorCount = MakeCount();
        _cursor.AddChild(_cursorCount);
        AddChild(_cursor);
    }

    private GridContainer MakeGrid()
    {
        var grid = new GridContainer { Columns = PlayerInventory.HotbarSize, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", SlotSpacing);
        grid.AddThemeConstantOverride("v_separation", SlotSpacing);
        return grid;
    }

    private SlotView MakeSlot(SlotView view)
    {
        view.Panel = new Panel { CustomMinimumSize = new Vector2(SlotSize, SlotSize), MouseFilter = MouseFilterEnum.Stop };
        view.Icon = MakeIcon();
        view.Panel.AddChild(view.Icon);
        view.Count = MakeCount();
        view.Panel.AddChild(view.Count);
        if (view.Armor is { } armorSlot)
        {
            // Faint letter for the empty armour slot (H, S, B…).
            view.Placeholder = MakeLabel(armorSlot.ToString()[..1], "HintLabel");
            view.Placeholder.HorizontalAlignment = HorizontalAlignment.Center;
            view.Placeholder.VerticalAlignment = VerticalAlignment.Center;
            view.Placeholder.SetAnchorsPreset(LayoutPreset.FullRect);
            view.Placeholder.Modulate = new Color(1, 1, 1, 0.5f);
            view.Panel.AddChild(view.Placeholder);
        }
        view.Panel.GuiInput += ev => OnSlotInput(view, ev);
        view.Panel.MouseEntered += () =>
        {
            _hovered = view;
            ShowTooltip(view);
            Refresh();
        };
        view.Panel.MouseExited += () =>
        {
            if (_hovered == view)
                _hovered = null;
            _tooltip.Hide();
            Refresh();
        };
        _views.Add(view);
        return view;
    }

    private TextureRect MakeIcon()
    {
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
        return icon;
    }

    private Label MakeCount()
    {
        var count = new Label { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore };
        count.Position = new Vector2(SlotSize - 14, SlotSize - 13);
        count.Size = new Vector2(12, 12);
        count.AddThemeConstantOverride("outline_size", 2);
        count.AddThemeColorOverride("font_outline_color", Colors.Black);
        return count;
    }
}
