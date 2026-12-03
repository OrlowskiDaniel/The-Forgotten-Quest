using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.UI;

/// <summary>Hearts (2 HP per heart), the current quest and short popup messages. Listens to EventBus only.</summary>
public partial class Hud : Control
{
    [Export] public Texture2D HeartFull { get; set; }
    [Export] public Texture2D HeartHalf { get; set; }
    [Export] public Texture2D HeartEmpty { get; set; }
    [Export] public int HealthPerHeart { get; set; } = 2;
    [Export] public float NotificationSeconds { get; set; } = 2.5f;

    private HBoxContainer _hearts;
    private Control _questPanel;
    private Label _questTitle;
    private Label _notification;
    private Tween _notificationTween;

    public override void _Ready()
    {
        _hearts = GetNode<HBoxContainer>("%Hearts");
        _questPanel = GetNode<Control>("%QuestPanel");
        _questTitle = GetNode<Label>("%QuestTitle");
        _notification = GetNode<Label>("%Notification");
        _notification.Modulate = Colors.Transparent;

        EventBus bus = EventBus.Instance;
        bus.PlayerHealthChanged += OnHealthChanged;
        bus.QuestUpdated += OnQuestChanged;
        bus.QuestCompleted += OnQuestChanged;
        bus.NotificationRequested += ShowNotification;
        Refresh();
    }

    public override void _ExitTree()
    {
        EventBus bus = EventBus.Instance;
        bus.PlayerHealthChanged -= OnHealthChanged;
        bus.QuestUpdated -= OnQuestChanged;
        bus.QuestCompleted -= OnQuestChanged;
        bus.NotificationRequested -= ShowNotification;
    }

    /// <summary>Redraw everything from GameState/QuestManager (e.g. when a new run starts).</summary>
    public void Refresh()
    {
        OnHealthChanged(GameState.Instance.Health, GameState.Instance.MaxHealth);
        OnQuestChanged("");
        _notificationTween?.Kill();
        _notification.Modulate = Colors.Transparent;
    }

    private void OnHealthChanged(int current, int max)
    {
        int heartCount = Mathf.CeilToInt(max / (float)HealthPerHeart);
        while (_hearts.GetChildCount() < heartCount)
            _hearts.AddChild(new TextureRect { StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(16, 16) });
        while (_hearts.GetChildCount() > heartCount)
        {
            Node last = _hearts.GetChild(_hearts.GetChildCount() - 1);
            _hearts.RemoveChild(last);
            last.QueueFree();
        }

        for (int i = 0; i < heartCount; i++)
        {
            int inThisHeart = Mathf.Clamp(current - i * HealthPerHeart, 0, HealthPerHeart);
            _hearts.GetChild<TextureRect>(i).Texture =
                inThisHeart >= HealthPerHeart ? HeartFull : inThisHeart > 0 ? HeartHalf : HeartEmpty;
        }
    }

    private void OnQuestChanged(StringName _)
    {
        QuestData shown = null;
        foreach (QuestData quest in QuestManager.Instance.ActiveQuests)
        {
            shown = quest;
            break;
        }
        _questPanel.Visible = shown != null;
        if (shown != null)
            _questTitle.Text = shown.Title;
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
