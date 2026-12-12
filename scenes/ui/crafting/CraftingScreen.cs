using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Objects;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// The crafting window a crafting NPC (the blacksmith) opens: one row per RecipeData with the result,
/// the ingredients ("Wooden Planks 4 / 6", red while missing) and a Craft button. Crafting takes the
/// ingredients out of the inventory and adds the result (dropped at the player's feet if it doesn't fit).
/// Only opened through OpenWith(...), never with a key. Built in code; the scene file only holds this script.
/// </summary>
public partial class CraftingScreen : MenuScreen
{
    public static CraftingScreen Instance { get; private set; }

    [Export] public AudioStream CraftSound { get; set; }
    [Export] public AudioStream CannotSound { get; set; }
    [Export] public Color HaveColor { get; set; } = new("1ebc73");
    [Export] public Color MissingColor { get; set; } = new("e83b3b");
    [Export] public Color DimColor { get; set; } = new(0, 0, 0, 0.55f);

    // Only used to close it again (and so Tab doesn't open the inventory on top of it).
    protected override StringName ToggleAction => InputActions.Inventory;

    private sealed class Row
    {
        public RecipeData Recipe;
        public Label Ingredients;
        public Button Craft;
    }

    private readonly List<Row> _rows = new();
    private Label _title;
    private Label _info;
    private VBoxContainer _list;
    private IReadOnlyList<RecipeData> _recipes = System.Array.Empty<RecipeData>();

    private string _verb = "Craft";
    private string _pastVerb = "Crafted";
    private AudioStream _sound;

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        base._Ready();
        Build();
        EventBus.Instance.InventoryChanged += RefreshIfOpen;
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        EventBus.Instance.InventoryChanged -= RefreshIfOpen;
        if (Instance == this)
            Instance = null;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Close with Tab/Esc like the other menus, but never open from a key.
        if (Visible)
            base._UnhandledInput(@event);
    }

    /// <summary>Opens the window with these recipes, e.g. from Npc when "Craft" is chosen.</summary>
    /// <param name="verb">Button text: "Craft" at a forge, "Buy" at a merchant (recipes that cost coins).</param>
    /// <param name="sound">Played on a successful craft / purchase instead of CraftSound (a merchant's coin jingle).</param>
    public void OpenWith(string title, IReadOnlyList<RecipeData> recipes, string verb = "Craft", string pastVerb = "Crafted",
        AudioStream sound = null)
    {
        if (Visible || !CanOpenNow())
            return;
        _sound = sound;
        _verb = verb;
        _pastVerb = pastVerb;
        _recipes = recipes;
        _title.Text = title;
        Open();
    }

    protected override void OnOpened()
    {
        foreach (Node child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }
        _rows.Clear();
        foreach (RecipeData recipe in _recipes)
            if (recipe?.Result != null)
                _list.AddChild(MakeRow(recipe));
        _info.Text = $"Pick something to {_verb.ToLower()}.";
        Refresh();
        if (_rows.Count > 0)
            _rows[0].Craft.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void RefreshIfOpen()
    {
        if (Visible)
            Refresh();
    }

    private void Refresh()
    {
        foreach (Row row in _rows)
        {
            row.Ingredients.Text = DescribeIngredients(row.Recipe, out bool canCraft);
            row.Ingredients.AddThemeColorOverride("font_color", canCraft ? HaveColor : MissingColor);
            row.Craft.Disabled = !canCraft;
        }
    }

    private static string DescribeIngredients(RecipeData recipe, out bool canCraft)
    {
        canCraft = true;
        var parts = new List<string>();
        for (int i = 0; i < recipe.Ingredients.Count; i++)
        {
            ItemData item = recipe.Ingredients[i];
            if (item == null)
                continue;
            int need = recipe.CountFor(i);
            int have = GameState.Instance.Inventory.CountOf(item.Key);
            if (have < need)
                canCraft = false;
            parts.Add($"{item.DisplayName} {Mathf.Min(have, 999)}/{need}");
        }
        return string.Join("   ", parts);
    }

    private void Craft(Row row)
    {
        RecipeData recipe = row.Recipe;
        DescribeIngredients(recipe, out bool canCraft);
        if (!canCraft)
        {
            AudioManager.Instance.PlaySfx(CannotSound);
            return;
        }
        var inventory = GameState.Instance.Inventory;
        for (int i = 0; i < recipe.Ingredients.Count; i++)
            if (recipe.Ingredients[i] != null)
                inventory.Remove(recipe.Ingredients[i].Key, recipe.CountFor(i));

        int count = Mathf.Max(1, recipe.ResultCount);
        int left = inventory.Add(recipe.Result, count);
        if (left > 0 && GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player && SceneManager.Instance.CurrentLevel != null)
        {
            Pickup.Spawn(SceneManager.Instance.CurrentLevel, recipe.Result, left, player.GlobalPosition + new Vector2(18, 0),
                player.GlobalPosition + new Vector2(0, -20), 1f);
            _info.Text = $"{_pastVerb} {recipe.Result.DisplayName}! (Inventory full: it's on the ground.)";
        }
        else
            _info.Text = count > 1 ? $"{_pastVerb} {count}x {recipe.Result.DisplayName}!" : $"{_pastVerb} {recipe.Result.DisplayName}!";
        AudioManager.Instance.PlaySfx(_sound ?? CraftSound, false);
        Refresh();
    }

    // ---------- Layout ----------

    private Control MakeRow(RecipeData recipe)
    {
        var row = new Row { Recipe = recipe };
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 6);

        var icon = new TextureRect
        {
            Texture = recipe.Result.Icon,
            CustomMinimumSize = new Vector2(18, 18),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        box.AddChild(icon);

        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        text.AddThemeConstantOverride("separation", 0);
        int count = Mathf.Max(1, recipe.ResultCount);
        text.AddChild(MakeLabel(count > 1 ? $"{recipe.Result.DisplayName} x{count}" : recipe.Result.DisplayName));
        row.Ingredients = MakeLabel("", "HintLabel");
        text.AddChild(row.Ingredients);
        box.AddChild(text);

        row.Craft = new Button { Text = _verb, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.Craft.Pressed += () => Craft(row);
        row.Craft.FocusEntered += () => ShowInfo(recipe);
        row.Craft.MouseEntered += () => ShowInfo(recipe);
        box.AddChild(row.Craft);

        _rows.Add(row);
        return box;
    }

    private void ShowInfo(RecipeData recipe) => _info.Text = recipe.Result.Description;

    private void Build()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        var dim = new ColorRect { Color = DimColor, MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300, 0) };
        center.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);

        var header = new HBoxContainer();
        column.AddChild(header);
        _title = MakeLabel("Crafting", "HeaderLabel");
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_title);
        header.AddChild(MakeLabel("[Esc] close", "HintLabel"));

        var frame = new PanelContainer { ThemeTypeVariation = "InsetPanel" };
        column.AddChild(frame);
        // Long recipe lists (the blacksmith's armour) scroll; the mouse wheel and focus move it.
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 200),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        frame.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_list);

        _info = MakeLabel("", "HintLabel");
        _info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _info.CustomMinimumSize = new Vector2(280, 24);
        column.AddChild(_info);
    }
}
