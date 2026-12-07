using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;
using TheForgottenQuest.Utils;
using FileAccess = Godot.FileAccess;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// Saves the run to user://savegame.json and loads it back for "Continue".
/// Autosaves while a level is played: every AutosaveSeconds, after a level change, at checkpoints,
/// after sleeping, when a quest completes, when going back to the main menu and when the window closes.
/// Items and quests are stored by resource path, so renaming a .tres breaks old saves for that entry only
/// (it is skipped on load).
/// </summary>
public partial class SaveManager : Node
{
	public static SaveManager Instance { get; private set; }

	public const string SavePath = "user://savegame.json";
	/// <summary>Bump when the format changes in a way old saves can't be read.</summary>
	public const int FormatVersion = 1;

	[Export] public float AutosaveSeconds { get; set; } = 60f;

	/// <summary>Main turns this on while a run is being played, off in the main menu.</summary>
	public bool AutosaveEnabled { get; set; }

	public bool HasSave => FileAccess.FileExists(SavePath);

	private double _timer;
	private bool _savePending;

	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		// The timer stops while the game is paused, but saving on quit must work from the pause menu too.
		ProcessMode = ProcessModeEnum.Always;
		EventBus.Instance.QuestCompleted += _ => RequestSave();
		EventBus.Instance.DayStarted += _ => RequestSave();
	}

	public override void _Process(double delta)
	{
		if (!AutosaveEnabled || GetTree().Paused)
			return;
		_timer += delta;
		if (_savePending || _timer >= AutosaveSeconds)
			Save();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest)
			Save();
	}

	/// <summary>Save at the next safe moment (not in the middle of a fade or a death).</summary>
	public void RequestSave() => _savePending = AutosaveEnabled;

	/// <summary>Writes the save file now. Skipped (returns false) while dead, fading or not playing.</summary>
	public bool Save()
	{
		if (!AutosaveEnabled)
			return false;
		GameState state = GameState.Instance;
		SceneManager scenes = SceneManager.Instance;
		if (scenes.IsChanging || scenes.CurrentLevel == null || state.Health <= 0
			|| GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
		{
			_savePending = true; // try again shortly
			return false;
		}

		_savePending = false;
		_timer = 0;
		try
		{
			SaveData data = Capture(state, scenes.CurrentLevel.SceneFilePath, player.GlobalPosition);
			string json = JsonSerializer.Serialize(data, JsonOptions);
			string path = ProjectSettings.GlobalizePath(SavePath);
			string temp = path + ".tmp";
			// Write to a temp file first so a crash mid-write never destroys the old save.
			File.WriteAllText(temp, json);
			File.Move(temp, path, true);
			return true;
		}
		catch (Exception e)
		{
			GD.PushError($"SaveManager: could not save: {e.Message}");
			return false;
		}
	}

	/// <summary>Reads the save file, or null when there is none or it can't be read.</summary>
	public SaveData ReadSave()
	{
		if (!HasSave)
			return null;
		try
		{
			string json = File.ReadAllText(ProjectSettings.GlobalizePath(SavePath));
			var data = JsonSerializer.Deserialize<SaveData>(json);
			if (data == null || data.Version > FormatVersion || string.IsNullOrEmpty(data.LevelScene)
				|| !ResourceLoader.Exists(data.LevelScene))
				return null;
			return data;
		}
		catch (Exception e)
		{
			GD.PushError($"SaveManager: could not read the save: {e.Message}");
			return null;
		}
	}

	public void DeleteSave()
	{
		string path = ProjectSettings.GlobalizePath(SavePath);
		if (File.Exists(path))
			File.Delete(path);
	}

	/// <summary>Puts a loaded save into GameState and QuestManager. Call after ResetRun / Reset.</summary>
	public static void Apply(SaveData data)
	{
		GameState state = GameState.Instance;

		// Flags first: the backpack flag decides how many inventory slots are usable.
		foreach (string flag in data.StoryFlags)
			state.StoryFlags.Add(flag);
		foreach (string item in data.StoryItems)
			state.Items.Add(item);

		state.RestoreStats(data.MaxHealth, data.Health, data.Xp, data.PlayerLevel);
		state.Day = data.Day;
		state.TimeOfDay = data.TimeOfDay;
		state.CheckpointScene = data.CheckpointScene ?? "";
		state.CheckpointPosition = data.CheckpointPosition?.ToVector() ?? Vector2.Inf;

		foreach (SlotSave slot in data.Inventory)
			if (LoadItem(slot.Item) is { } item)
				state.Inventory.SetSlot(slot.Index, new ItemStack(item, Mathf.Clamp(slot.Count, 1, item.MaxStack)));
		state.Inventory.Select(data.SelectedSlot);

		foreach (string path in data.Equipment)
			if (LoadItem(path) is ArmorData armor)
				state.Equipment.Equip(armor);

		foreach (var (tree, day) in data.FelledTrees)
			state.FelledTrees[tree] = day;

		foreach (PlacedSave placed in data.PlacedObjects)
			if (ResourceLoader.Exists(placed.Scene))
				state.PlacedObjects.Add(new PlacedObject(placed.Id, placed.Level, placed.Scene, placed.Position.ToVector()));

		foreach (var (id, slots) in data.Chests)
		{
			ChestStorage chest = state.GetChest(id);
			foreach (SlotSave slot in slots)
				if (LoadItem(slot.Item) is { } item)
					chest.SetSlot(slot.Index, new ItemStack(item, Mathf.Clamp(slot.Count, 1, item.MaxStack)));
		}

		QuestManager.Instance.Restore(data.Quests);
	}

	// ---------- Internals ----------

	private static SaveData Capture(GameState state, string level, Vector2 position)
	{
		var data = new SaveData
		{
			Version = FormatVersion,
			SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
			LevelScene = level,
			Position = Vec.From(position),
			CheckpointScene = state.CheckpointScene,
			CheckpointPosition = state.CheckpointPosition.IsFinite() ? Vec.From(state.CheckpointPosition) : null,
			MaxHealth = state.MaxHealth,
			Health = state.Health,
			Xp = state.Xp,
			PlayerLevel = state.Level,
			Day = state.Day,
			TimeOfDay = state.TimeOfDay,
			SelectedSlot = state.Inventory.SelectedSlot,
			Quests = QuestManager.Instance.Snapshot(),
		};

		for (int i = 0; i < PlayerInventory.Size; i++)
			if (state.Inventory.GetSlot(i) is { } stack && !string.IsNullOrEmpty(stack.Item.ResourcePath))
				data.Inventory.Add(new SlotSave(i, stack.Item.ResourcePath, stack.Count));

		foreach (ArmorData armor in state.Equipment.Worn.Values)
			if (!string.IsNullOrEmpty(armor.ResourcePath))
				data.Equipment.Add(armor.ResourcePath);

		foreach (StringName flag in state.StoryFlags)
			data.StoryFlags.Add(flag);
		foreach (StringName item in state.Items)
			data.StoryItems.Add(item);
		foreach (var (tree, day) in state.FelledTrees)
			data.FelledTrees[tree] = day;
		foreach (PlacedObject placed in state.PlacedObjects)
			data.PlacedObjects.Add(new PlacedSave(placed.Id, placed.LevelPath, placed.ScenePath, Vec.From(placed.Position)));

		foreach (var (id, chest) in state.Chests)
		{
			var slots = new List<SlotSave>();
			for (int i = 0; i < chest.SlotCount; i++)
				if (chest.GetSlot(i) is { } stack && !string.IsNullOrEmpty(stack.Item.ResourcePath))
					slots.Add(new SlotSave(i, stack.Item.ResourcePath, stack.Count));
			data.Chests[id] = slots;
		}
		return data;
	}

	private static ItemData LoadItem(string path) =>
		!string.IsNullOrEmpty(path) && ResourceLoader.Exists(path) ? GD.Load<ItemData>(path) : null;
}

// ---------- Save file format (JSON) ----------

public sealed record Vec(float X, float Y)
{
	public static Vec From(Vector2 v) => new(v.X, v.Y);
	public Vector2 ToVector() => new(X, Y);
}

public sealed record SlotSave(int Index, string Item, int Count);

public sealed record PlacedSave(string Id, string Level, string Scene, Vec Position);

public sealed class QuestSave
{
	/// <summary>Resource paths of the active quests, oldest touched first (the HUD tracks the last).</summary>
	public List<string> Active { get; set; } = new();
	public Dictionary<string, int> Progress { get; set; } = new();
	/// <summary>Resource paths of completed quests, in the order they were finished.</summary>
	public List<string> Completed { get; set; } = new();
	/// <summary>Quest ids whose "go back to the NPC" message was already shown.</summary>
	public List<string> ReadyAnnounced { get; set; } = new();
}

public sealed class SaveData
{
	public int Version { get; set; }
	public string SavedAt { get; set; } = "";
	/// <summary>Level scene the player was in, and where.</summary>
	public string LevelScene { get; set; } = "";
	public Vec Position { get; set; }
	public string CheckpointScene { get; set; } = "";
	public Vec CheckpointPosition { get; set; }

	public int MaxHealth { get; set; }
	public int Health { get; set; }
	public int Xp { get; set; }
	/// <summary>Experience level of the player.</summary>
	public int PlayerLevel { get; set; } = 1;
	public int Day { get; set; } = 1;
	public float TimeOfDay { get; set; }

	public int SelectedSlot { get; set; }
	public List<SlotSave> Inventory { get; set; } = new();
	public List<string> Equipment { get; set; } = new();
	public List<string> StoryFlags { get; set; } = new();
	public List<string> StoryItems { get; set; } = new();
	public Dictionary<string, int> FelledTrees { get; set; } = new();
	public List<PlacedSave> PlacedObjects { get; set; } = new();
	public Dictionary<string, List<SlotSave>> Chests { get; set; } = new();
	public QuestSave Quests { get; set; } = new();
}
