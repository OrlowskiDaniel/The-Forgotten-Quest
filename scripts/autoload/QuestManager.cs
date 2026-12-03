using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Autoload;

/// <summary>Tracks active quests and their progress, and hands out rewards on completion.</summary>
public partial class QuestManager : Node
{
    public static QuestManager Instance { get; private set; }

    private readonly Dictionary<StringName, QuestData> _active = new();
    private readonly Dictionary<StringName, int> _progress = new();
    private readonly HashSet<StringName> _completed = new();

    public IEnumerable<QuestData> ActiveQuests => _active.Values;

    public override void _EnterTree() => Instance = this;

    public void StartQuest(QuestData quest)
    {
        if (quest == null || _active.ContainsKey(quest.Id) || _completed.Contains(quest.Id))
            return;
        _active[quest.Id] = quest;
        _progress[quest.Id] = 0;
        EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
    }

    /// <summary>Call when something quest-relevant happens, e.g. ReportProgress(QuestType.Kill, "slime").</summary>
    public void ReportProgress(QuestType type, StringName targetId, int amount = 1)
    {
        // Copy the keys: completing a quest modifies _active.
        foreach (StringName id in new List<StringName>(_active.Keys))
        {
            QuestData quest = _active[id];
            if (quest.Type != type || quest.TargetId != targetId)
                continue;

            _progress[id] = Mathf.Min(_progress[id] + amount, quest.RequiredAmount);
            EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, id);
            if (_progress[id] >= quest.RequiredAmount)
                CompleteQuest(quest);
        }
    }

    public void CompleteQuest(QuestData quest)
    {
        if (quest == null || !_active.Remove(quest.Id))
            return;
        _completed.Add(quest.Id);
        if (quest.XpReward > 0)
            GameState.Instance.AddXp(quest.XpReward);
        GameState.Instance.Inventory.Add(quest.ItemReward);
        EventBus.Instance.EmitSignal(EventBus.SignalName.QuestCompleted, quest.Id);
    }

    public int GetProgress(StringName questId) => _progress.GetValueOrDefault(questId);
    public bool IsActive(StringName questId) => _active.ContainsKey(questId);
    public bool IsCompleted(StringName questId) => _completed.Contains(questId);

    public void Reset()
    {
        _active.Clear();
        _progress.Clear();
        _completed.Clear();
    }
}
