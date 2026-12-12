using System.Collections.Generic;
using System.Linq;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Quest journal (Q). Left: active quests, then completed ones (greyed out). Right: the selected
/// quest's description, objective with progress, and rewards. Built in code; the scene only holds
/// this script. Reads QuestManager.
/// </summary>
public partial class QuestLog : MenuScreen
{
    [Export] public Texture2D QuestIcon { get; set; }
    [Export] public Texture2D DoneIcon { get; set; }
    [Export] public Color DimColor { get; set; } = new(0, 0, 0, 0.55f);
    [Export] public Color CompletedColor { get; set; } = new("9babb2");
    [Export] public Vector2 PanelSize { get; set; } = new(420, 250);

    protected override StringName ToggleAction => InputActions.QuestLog;

    private VBoxContainer _list;
    private Label _title;
    private Label _status;
    private Label _description;
    private Label _objective;
    private Label _rewards;
    private Label _empty;
    private QuestData _selected;

    public override void _Ready()
    {
        base._Ready();
        Build();
    }

    protected override void OnOpened()
    {
        // Keep the selection if that quest is still in the journal, else the first active one.
        var all = AllQuests().ToList();
        if (_selected == null || !all.Contains(_selected))
            _selected = all.FirstOrDefault();
        RebuildList();
        ShowDetails(_selected);
    }

    private static IEnumerable<QuestData> AllQuests() =>
        QuestManager.Instance.ActiveQuests.Concat(QuestManager.Instance.CompletedQuests.Reverse());

    private void RebuildList()
    {
        foreach (Node child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }

        var active = QuestManager.Instance.ActiveQuests.ToList();
        var done = QuestManager.Instance.CompletedQuests.Reverse().ToList();
        _empty.Visible = active.Count == 0 && done.Count == 0;

        if (active.Count > 0)
            _list.AddChild(MakeLabel("Active", "HeaderLabel"));
        foreach (QuestData quest in active)
            _list.AddChild(MakeEntry(quest, false));
        if (done.Count > 0)
            _list.AddChild(MakeLabel("Completed", "HeaderLabel"));
        foreach (QuestData quest in done)
            _list.AddChild(MakeEntry(quest, true));
    }

    private Button MakeEntry(QuestData quest, bool completed)
    {
        var button = new Button
        {
            Text = quest.Title,
            Icon = completed ? DoneIcon : QuestIcon,
            ExpandIcon = true,
            Alignment = HorizontalAlignment.Left,
            ClipText = true,
            ToggleMode = true,
            ButtonPressed = quest == _selected,
            CustomMinimumSize = new Vector2(0, 20),
            FocusMode = FocusModeEnum.None,
        };
        button.AddThemeConstantOverride("icon_max_width", 14);
        if (completed)
            button.AddThemeColorOverride("font_color", CompletedColor);
        button.Pressed += () =>
        {
            _selected = quest;
            foreach (Node child in _list.GetChildren())
                if (child is Button other)
                    other.SetPressedNoSignal(other == button);
            UiAudio.PlayMove();
            ShowDetails(quest);
        };
        return button;
    }

    private void ShowDetails(QuestData quest)
    {
        bool has = quest != null;
        _title.Visible = _status.Visible = _description.Visible = _objective.Visible = _rewards.Visible = has;
        if (!has)
            return;

        QuestManager quests = QuestManager.Instance;
        bool completed = quests.IsCompleted(quest.Id);
        _title.Text = quest.Title;
        _status.Text = completed ? "Completed" : "In progress";
        _status.AddThemeColorOverride("font_color", completed ? new Color("1ebc73") : new Color("fbb954"));
        _description.Text = quest.Description;

        int progress = completed ? quest.RequiredAmount : quests.GetProgress(quest.Id);
        string verb = quest.Type switch
        {
            QuestType.Kill => "Defeat",
            QuestType.Collect => "Collect",
            QuestType.Activate => "Light",
            _ => "Talk to",
        };
        string target = !string.IsNullOrEmpty(quest.TargetName) ? quest.TargetName : Humanize(quest.TargetId);
        progress = Mathf.Min(progress, quest.RequiredAmount);
        _objective.Text = quest.RequiredAmount > 1
            ? $"Objective: {verb} {quest.RequiredAmount} {target}  ({progress} / {quest.RequiredAmount})"
            : $"Objective: {verb} {target}" + (completed ? "  (done)" : "");
        if (quest.HasSecondObjective)
            _objective.Text += $"\nAlso collect {quest.AlsoCollectAmount} {quest.AlsoCollectName}  ({quests.GetSecondProgress(quest)} / {quest.AlsoCollectAmount})";
        if (!completed && quests.IsObjectiveDone(quest.Id) && !string.IsNullOrEmpty(quest.TurnInHint))
            _objective.Text += "\n" + quest.TurnInHint;

        var rewards = new List<string>();
        if (quest.XpReward > 0)
            rewards.Add($"{quest.XpReward} XP");
        if (quest.ItemReward != null)
            rewards.Add(quest.ItemRewardCount > 1 ? $"{quest.ItemRewardCount}x {quest.ItemReward.DisplayName}" : quest.ItemReward.DisplayName);
        if (!string.IsNullOrEmpty(quest.RewardFlagText))
            rewards.Add(quest.RewardFlagText);
        _rewards.Text = rewards.Count > 0 ? "Reward: " + string.Join(", ", rewards) : "";
    }

    /// <summary>"dark_forest_slime" → "dark forest slime".</summary>
    private static string Humanize(StringName id) => id.ToString().Replace('_', ' ');

    private void Build()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        var dim = new ColorRect { Color = DimColor, MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = PanelSize };
        center.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);

        var header = new HBoxContainer();
        column.AddChild(header);
        var title = MakeLabel("Quest Journal", "HeaderLabel");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(MakeLabel($"[{Settings.GetPrimaryKeyName(InputActions.QuestLog)}] close", "HintLabel"));

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 8);
        column.AddChild(body);

        var listFrame = new PanelContainer { ThemeTypeVariation = "InsetPanel", CustomMinimumSize = new Vector2(150, 0) };
        body.AddChild(listFrame);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        listFrame.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 2);
        scroll.AddChild(_list);

        var details = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        details.AddThemeConstantOverride("separation", 6);
        body.AddChild(details);
        _empty = MakeLabel("No quests yet.\nTalk to people to find work.", "HintLabel");
        details.AddChild(_empty);
        _title = MakeLabel("", "HeaderLabel");
        details.AddChild(_title);
        _status = MakeLabel("");
        details.AddChild(_status);
        _description = MakeLabel("");
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _description.CustomMinimumSize = new Vector2(220, 0);
        details.AddChild(_description);
        _objective = MakeLabel("");
        _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _objective.CustomMinimumSize = new Vector2(220, 0);
        details.AddChild(_objective);
        _rewards = MakeLabel("", "", new Color("f9c22b"));
        details.AddChild(_rewards);
    }
}
