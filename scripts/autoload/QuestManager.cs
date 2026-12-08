using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// Tracks active quests and their progress, and hands out rewards on completion.
/// Kill and Talk quests count events (ReportProgress). Collect quests count what the player is
/// carrying right now, so dropping the item lowers the count again.
/// A quest with a TurnInNpc waits for the player to go back to that NPC once the objective is done
/// (the NPC's turn-in dialogue completes it); otherwise it completes as soon as the objective is done.
/// </summary>
public partial class QuestManager : Node
{
	public static QuestManager Instance { get; private set; }

	[Export] public AudioStream CompleteSound { get; set; }

	private readonly Dictionary<StringName, QuestData> _active = new();
	private readonly Dictionary<StringName, int> _progress = new();
	private readonly HashSet<StringName> _completed = new();
	// Quests whose "objective done, go back" message was already shown.
	private readonly HashSet<StringName> _readyAnnounced = new();
	// Completed quests in the order they were finished, for the quest journal.
	private readonly List<QuestData> _completedList = new();
	// Active quests in the order they were started or last advanced: the HUD tracks the last one.
	private readonly List<QuestData> _recent = new();

	public IEnumerable<QuestData> ActiveQuests => _active.Values;
	public IReadOnlyList<QuestData> CompletedQuests => _completedList;
	/// <summary>The active quest the player touched most recently (shown in the HUD), or null.</summary>
	public QuestData TrackedQuest => _recent.Count > 0 ? _recent[^1] : null;

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		CompleteSound ??= GD.Load<AudioStream>("res://assets/audio/sfx/pixellab/sfx-09b-quest-complete.wav");
		EventBus.Instance.InventoryChanged += CheckCollectQuests;
		EventBus.Instance.ItemPicked += OnItemPicked;
	}

	public override void _ExitTree()
	{
		EventBus.Instance.InventoryChanged -= CheckCollectQuests;
		EventBus.Instance.ItemPicked -= OnItemPicked;
	}

	public void StartQuest(QuestData quest)
	{
		if (quest == null || _active.ContainsKey(quest.Id) || _completed.Contains(quest.Id))
			return;
		_active[quest.Id] = quest;
		_progress[quest.Id] = 0;
		Touch(quest);
		EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
		// The player may already carry what a Collect quest asks for.
		CheckObjective(quest);
	}

	/// <summary>Call when something quest-relevant happens, e.g. ReportProgress(QuestType.Kill, "slime").</summary>
	public void ReportProgress(QuestType type, StringName targetId, int amount = 1)
	{
		if (targetId == null || targetId.IsEmpty)
			return;
		// Copy the values: completing a quest modifies _active.
		foreach (QuestData quest in new List<QuestData>(_active.Values))
		{
			if (quest.Type != type || quest.TargetId != targetId || quest.Type == QuestType.Collect)
				continue;
			if (_progress[quest.Id] >= quest.RequiredAmount)
				continue;
			_progress[quest.Id] = Mathf.Min(_progress[quest.Id] + amount, quest.RequiredAmount);
			Touch(quest);
			EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
			CheckObjective(quest);
		}
	}

	public void CompleteQuest(QuestData quest)
	{
		if (quest == null || !_active.Remove(quest.Id))
			return;
		_recent.Remove(quest);
		GameState state = GameState.Instance;

		if (quest.Type == QuestType.Collect && quest.ConsumeItems)
		{
			int removed = state.Inventory.Remove(quest.TargetId, quest.RequiredAmount);
			if (removed < quest.RequiredAmount)
				state.Items.Remove(quest.TargetId);
		}
		if (quest.HasSecondObjective && quest.ConsumeItems)
			state.Inventory.Remove(quest.AlsoCollectId, quest.AlsoCollectAmount);

		_completed.Add(quest.Id);
		_completedList.Add(quest);
		if (quest.XpReward > 0)
			state.AddXp(quest.XpReward);
		if (!quest.RewardFlag.IsEmpty)
			state.StoryFlags.Add(quest.RewardFlag);
		GiveItemReward(quest);

		AudioManager.Instance.PlaySfx(CompleteSound, false);
		EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Quest complete: {quest.Title}");
		EventBus.Instance.EmitSignal(EventBus.SignalName.QuestCompleted, quest.Id);
		// Flags like the backpack change what the inventory can hold.
		EventBus.Instance.EmitSignal(EventBus.SignalName.InventoryChanged);
	}

	public int GetProgress(StringName questId)
	{
		if (_completed.Contains(questId))
			return int.MaxValue;
		if (!_active.TryGetValue(questId, out QuestData quest))
			return 0;
		if (quest.Type == QuestType.Collect)
			return Mathf.Min(CountCarried(quest.TargetId), quest.RequiredAmount);
		return _progress.GetValueOrDefault(questId);
	}

	public bool IsActive(StringName questId) => _active.ContainsKey(questId);
	public bool IsCompleted(StringName questId) => _completed.Contains(questId);

	/// <summary>Active and its objective is done (waiting to be handed in).</summary>
	public bool IsObjectiveDone(StringName questId) =>
		_active.TryGetValue(questId, out QuestData quest) && ObjectiveMet(quest);

	/// <summary>How many of the quest's AlsoCollect item the player carries (capped at the amount asked for).</summary>
	public int GetSecondProgress(QuestData quest)
	{
		if (quest == null || !quest.HasSecondObjective)
			return 0;
		if (_completed.Contains(quest.Id))
			return quest.AlsoCollectAmount;
		return Mathf.Min(CountCarried(quest.AlsoCollectId), quest.AlsoCollectAmount);
	}

	private bool ObjectiveMet(QuestData quest) => GetProgress(quest.Id) >= quest.RequiredAmount
		&& (!quest.HasSecondObjective || GetSecondProgress(quest) >= quest.AlsoCollectAmount);

	public void Reset()
	{
		_active.Clear();
		_progress.Clear();
		_completed.Clear();
		_completedList.Clear();
		_readyAnnounced.Clear();
		_recent.Clear();
	}

	// ---------- Save / load (SaveManager) ----------

	public QuestSave Snapshot()
	{
		var save = new QuestSave();
		// _recent holds every active quest in "last touched" order; keep that order for the HUD.
		foreach (QuestData quest in _recent)
			if (_active.ContainsKey(quest.Id) && !string.IsNullOrEmpty(quest.ResourcePath))
				save.Active.Add(quest.ResourcePath);
		foreach (QuestData quest in _active.Values)
			if (!_recent.Contains(quest) && !string.IsNullOrEmpty(quest.ResourcePath))
				save.Active.Insert(0, quest.ResourcePath);
		foreach (var (id, progress) in _progress)
			save.Progress[id] = progress;
		foreach (QuestData quest in _completedList)
			if (!string.IsNullOrEmpty(quest.ResourcePath))
				save.Completed.Add(quest.ResourcePath);
		foreach (StringName id in _readyAnnounced)
			save.ReadyAnnounced.Add(id);
		return save;
	}

	/// <summary>Replaces all quest state with a saved one. No rewards, sounds or notifications.</summary>
	public void Restore(QuestSave save)
	{
		Reset();
		if (save == null)
			return;
		foreach (string path in save.Completed)
		{
			if (LoadQuest(path) is not { } quest || !_completed.Add(quest.Id))
				continue;
			_completedList.Add(quest);
		}
		foreach (string path in save.Active)
		{
			if (LoadQuest(path) is not { } quest || _completed.Contains(quest.Id) || _active.ContainsKey(quest.Id))
				continue;
			_active[quest.Id] = quest;
			_progress[quest.Id] = save.Progress.GetValueOrDefault(quest.Id, 0);
			_recent.Add(quest);
		}
		foreach (string id in save.ReadyAnnounced)
			if (_active.ContainsKey(id))
				_readyAnnounced.Add(id);
		EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, "");
	}

	private static QuestData LoadQuest(string path) =>
		!string.IsNullOrEmpty(path) && ResourceLoader.Exists(path) ? GD.Load<QuestData>(path) : null;

	// ---------- Internals ----------

	private static int CountCarried(StringName itemId)
	{
		GameState state = GameState.Instance;
		return state.Inventory.CountOf(itemId) + (state.HasItem(itemId) ? 1 : 0);
	}

	private void OnItemPicked(StringName itemId) => CheckCollectQuests();

	private void CheckCollectQuests()
	{
		foreach (QuestData quest in new List<QuestData>(_active.Values))
		{
			if (quest.HasSecondObjective)
			{
				EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
				CheckObjective(quest);
			}
			if (quest.Type != QuestType.Collect)
				continue;
			int now = GetProgress(quest.Id);
			if (now != _progress[quest.Id])
			{
				_progress[quest.Id] = now;
				if (now > 0)
					Touch(quest);
				EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
			}
			CheckObjective(quest);
		}
	}

	private void CheckObjective(QuestData quest)
	{
		if (!_active.ContainsKey(quest.Id))
			return;
		if (!ObjectiveMet(quest))
		{
			_readyAnnounced.Remove(quest.Id); // e.g. the collected item was dropped again
			return;
		}
		if (quest.TurnInNpc.IsEmpty)
		{
			CompleteQuest(quest);
			return;
		}
		if (_readyAnnounced.Add(quest.Id))
		{
			string hint = string.IsNullOrEmpty(quest.TurnInHint) ? "Objective done!" : quest.TurnInHint;
			EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, hint);
			EventBus.Instance.EmitSignal(EventBus.SignalName.QuestUpdated, quest.Id);
		}
	}

	private void Touch(QuestData quest)
	{
		_recent.Remove(quest);
		_recent.Add(quest);
	}

	private static void GiveItemReward(QuestData quest)
	{
		if (quest.ItemReward == null)
			return;
		int count = Mathf.Max(1, quest.ItemRewardCount);
		int left = GameState.Instance.Inventory.Add(quest.ItemReward, count);
		string name = count > 1 ? $"{count}x {quest.ItemReward.DisplayName}" : quest.ItemReward.DisplayName;
		EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Got {name}!");
		if (left <= 0)
			return;
		// No room: drop the rest at the player's feet.
		if (Engine.GetMainLoop() is SceneTree tree && tree.GetFirstNodeInGroup(Utils.Groups.Player) is Node2D player
			&& SceneManager.Instance.CurrentLevel != null)
		{
			Objects.Pickup.Spawn(SceneManager.Instance.CurrentLevel, quest.ItemReward, left,
				player.GlobalPosition + new Vector2(20, 0), player.GlobalPosition + new Vector2(0, -20), 1f);
		}
	}
}
