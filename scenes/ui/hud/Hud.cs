using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.UI;

/// <summary>
/// Top-left: health bar, level + XP bar, day and time of day. Top-right: the tracked quest with its
/// progress. Centre: short popup messages. Listens to EventBus only.
/// </summary>
public partial class Hud : Control
{
    [Export] public float NotificationSeconds { get; set; } = 2.5f;
    [Export] public Texture2D HeartIcon { get; set; }

    private StatBar _healthBar;
    private StatBar _xpBar;
    private Label _levelLabel;
    private Label _clockLabel;
    private Control _questPanel;
    private Label _questTitle;
    private Label _questProgress;
    private Label _notification;
    private Tween _notificationTween;
    private Tween _levelTween;
    private string _lastClock = "";

    public override void _Ready()
    {
        _healthBar = GetNode<StatBar>("%HealthBar");
        _xpBar = GetNode<StatBar>("%XpBar");
        _levelLabel = GetNode<Label>("%LevelLabel");
        _clockLabel = GetNode<Label>("%ClockLabel");
        _questPanel = GetNode<Control>("%QuestPanel");
        _questTitle = GetNode<Label>("%QuestTitle");
        _questProgress = GetNode<Label>("%QuestProgress");
        _notification = GetNode<Label>("%Notification");
        _notification.Modulate = Colors.Transparent;
        if (HeartIcon != null)
            GetNode<TextureRect>("%HeartIcon").Texture = HeartIcon;

        EventBus bus = EventBus.Instance;
        bus.PlayerHealthChanged += OnHealthChanged;
        bus.XpChanged += OnXpChanged;
        bus.LevelUp += OnLevelUp;
        bus.QuestUpdated += OnQuestChanged;
        bus.QuestCompleted += OnQuestChanged;
        bus.NotificationRequested += ShowNotification;
        Refresh();
    }

    public override void _ExitTree()
    {
        EventBus bus = EventBus.Instance;
        bus.PlayerHealthChanged -= OnHealthChanged;
        bus.XpChanged -= OnXpChanged;
        bus.LevelUp -= OnLevelUp;
        bus.QuestUpdated -= OnQuestChanged;
        bus.QuestCompleted -= OnQuestChanged;
        bus.NotificationRequested -= ShowNotification;
    }

    public override void _Process(double delta)
    {
        // The clock only changes a few times per day; update the label when the text changes.
        DayNight clock = DayNight.Instance;
        string text = $"Day {clock.Day} - {clock.PartOfDay}";
        if (text != _lastClock)
        {
            _lastClock = text;
            _clockLabel.Text = text;
            _clockLabel.Modulate = clock.IsNight ? new Color("8fd3ff") : new Color("fbb954");
        }
    }

    /// <summary>Redraw everything from GameState/QuestManager (e.g. when a new run starts).</summary>
    public void Refresh()
    {
        GameState state = GameState.Instance;
        _healthBar.SetValues(state.Health, state.MaxHealth, true);
        _xpBar.SetValues(state.Xp, state.XpToNextLevel, true);
        _xpBar.TextOverride = $"{state.Xp} / {state.XpToNextLevel} XP";
        _levelLabel.Text = $"Lv {state.Level}";
        OnQuestChanged("");
        _notificationTween?.Kill();
        _notification.Modulate = Colors.Transparent;
        _lastClock = "";
    }

    private void OnHealthChanged(int current, int max) => _healthBar.SetValues(current, max);

    private void OnXpChanged(int xp, int xpToNextLevel)
    {
        _xpBar.SetValues(xp, xpToNextLevel);
        _xpBar.TextOverride = $"{xp} / {xpToNextLevel} XP";
    }

    private void OnLevelUp(int level)
    {
        _levelLabel.Text = $"Lv {level}";
        _levelTween?.Kill();
        _levelLabel.PivotOffset = _levelLabel.Size / 2f;
        _levelLabel.Scale = Vector2.One * 1.6f;
        _levelLabel.Modulate = new Color("f9c22b");
        _levelTween = CreateTween().SetParallel();
        _levelTween.TweenProperty(_levelLabel, "scale", Vector2.One, 0.4).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _levelTween.TweenProperty(_levelLabel, "modulate", Colors.White, 1.2);
    }

    private void OnQuestChanged(StringName _)
    {
        QuestManager quests = QuestManager.Instance;
        QuestData shown = quests.TrackedQuest;
        _questPanel.Visible = shown != null;
        if (shown == null)
            return;
        _questTitle.Text = shown.Title;
        if (quests.IsObjectiveDone(shown.Id) && !string.IsNullOrEmpty(shown.TurnInHint))
        {
            _questProgress.Visible = true;
            _questProgress.Text = shown.TurnInHint;
            return;
        }
        bool counted = shown.RequiredAmount > 1 || shown.HasSecondObjective;
        _questProgress.Visible = counted;
        if (!counted)
            return;
        _questProgress.Text = $"{Mathf.Min(quests.GetProgress(shown.Id), shown.RequiredAmount)} / {shown.RequiredAmount}";
        if (shown.HasSecondObjective)
            _questProgress.Text += $"  +  {quests.GetSecondProgress(shown)} / {shown.AlsoCollectAmount} {shown.AlsoCollectName}";
    }

    private void ShowNotification(string text)
    {
        _notification.Text = text;
        _notificationTween?.Kill();
        _notificationTween = CreateTween();
        _notificationTween.TweenProperty(_notification, "modulate", Colors.White, 0.2);
        _notificationTween.TweenInterval(NotificationSeconds);
        _notificationTween.TweenProperty(_notification, "modulate", Colors.Transparent, 0.4);
    }
}
