using System;
using System.Threading.Tasks;
using Godot;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// Swaps the current level inside main.tscn's LevelContainer, with a fade to black.
/// Levels place Marker2D spawn points in the "spawn_points" group; the player is in the "player" group.
/// </summary>
public partial class SceneManager : Node
{
	public static SceneManager Instance { get; private set; }

	[Export] public float FadeSeconds { get; set; } = 0.3f;

	/// <summary>Set by Main on startup.</summary>
	public Node LevelContainer { get; set; }
	public Node CurrentLevel { get; private set; }
	public bool IsChanging { get; private set; }

	private ColorRect _fade;

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		var layer = new CanvasLayer { Layer = 100 };
		AddChild(layer);
		_fade = new ColorRect
		{
			Color = Colors.Black,
			Modulate = new Color(1, 1, 1, 0),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		_fade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(_fade);
	}

	/// <summary>
	/// Load a level scene and move the player to the named spawn point (if any).
	/// onBlack runs while the screen is fully black (e.g. to hide the main menu).
	/// </summary>
	public async void ChangeLevel(string scenePath, string spawnPointName = "", Action onBlack = null)
	{
		if (IsChanging || LevelContainer == null)
		{
			if (LevelContainer == null)
				GD.PushError("SceneManager.LevelContainer is not set (is main.tscn the main scene?).");
			return;
		}
		IsChanging = true;

		await Fade(1f);
		LoadLevel(scenePath);
		if (!string.IsNullOrEmpty(spawnPointName))
			MovePlayerToSpawn(spawnPointName);
		onBlack?.Invoke();
		await Fade(0f);

		IsChanging = false;
		SaveManager.Instance?.RequestSave();
	}

	/// <summary>
	/// The scene file of the level a node is in (walks up to the level root). Use this instead of
	/// Owner.SceneFilePath: inside an instanced sub-scene (e.g. an area of a level) Owner is that
	/// sub-scene, not the level.
	/// </summary>
	public string LevelPathOf(Node node)
	{
		for (Node n = node; n != null; n = n.GetParent())
			if (n.GetParent() == LevelContainer && !string.IsNullOrEmpty(n.SceneFilePath))
				return n.SceneFilePath;
		return (CurrentLevel as Node)?.SceneFilePath ?? node?.Owner?.SceneFilePath ?? "";
	}

	/// <summary>Reload the checkpoint level and put the player at the checkpoint with full health.</summary>
	public async void RespawnAtCheckpoint()
	{
		GameState state = GameState.Instance;
		string diedIn = CurrentLevel?.SceneFilePath ?? "";
		if (string.IsNullOrEmpty(state.CheckpointScene))
		{
			// No checkpoint yet: start over in the level we died in.
			state.CheckpointScene = diedIn;
			state.CheckpointPosition = Vector2.Inf;
		}
		if (string.IsNullOrEmpty(state.CheckpointScene))
			return;
		// Something else is fading (a door, sleeping): try again once it is done instead of giving up,
		// otherwise the player would stay dead forever.
		if (IsChanging)
		{
			GetTree().CreateTimer(0.25).Timeout += RespawnAtCheckpoint;
			return;
		}
		IsChanging = true;

		await Fade(1f);
		// Restore health first: the new Player reads GameState.Health in its _Ready.
		state.SetHealth(state.MaxHealth);
		LoadLevel(state.CheckpointScene);
		bool hasPlayer = GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D;
		if (!hasPlayer && !string.IsNullOrEmpty(diedIn) && diedIn != state.CheckpointScene)
		{
			// A broken checkpoint (not a playable level): fall back to the start of the level we died in.
			GD.PushError($"SceneManager: checkpoint scene {state.CheckpointScene} has no player; respawning in {diedIn}.");
			state.CheckpointScene = diedIn;
			state.CheckpointPosition = Vector2.Inf;
			LoadLevel(diedIn);
		}
		if (GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player)
		{
			if (state.CheckpointPosition.IsFinite())
				player.GlobalPosition = state.CheckpointPosition;
			else
				state.CheckpointPosition = player.GlobalPosition; // the level's own start
			player.GetNodeOrNull<Camera2D>("Camera2D")?.ResetSmoothing();
		}
		await Fade(0f);

		IsChanging = false;
		SaveManager.Instance?.RequestSave();
	}

	/// <summary>Fade to black, run onBlack (e.g. skip the night), fade back in. The level stays.</summary>
	public async void FadeThrough(Action onBlack, float holdSeconds = 0.6f)
	{
		if (IsChanging)
			return;
		IsChanging = true;
		await Fade(1f);
		onBlack?.Invoke();
		await ToSignal(GetTree().CreateTimer(holdSeconds), SceneTreeTimer.SignalName.Timeout);
		await Fade(0f);
		IsChanging = false;
	}

	/// <summary>Fade out, remove the current level (back to the menu), run onBlack, fade in.</summary>
	public async void UnloadLevel(Action onBlack = null)
	{
		if (IsChanging)
			return;
		IsChanging = true;

		await Fade(1f);
		if (CurrentLevel != null)
		{
			LevelContainer.RemoveChild(CurrentLevel);
			CurrentLevel.QueueFree();
			CurrentLevel = null;
		}
		onBlack?.Invoke();
		await Fade(0f);

		IsChanging = false;
	}

	private void LoadLevel(string scenePath)
	{
		var packed = GD.Load<PackedScene>(scenePath);
		if (packed == null)
		{
			GD.PushError($"SceneManager: could not load {scenePath}");
			return;
		}

		if (CurrentLevel != null)
		{
			LevelContainer.RemoveChild(CurrentLevel); // remove now so group lookups don't find the old level
			CurrentLevel.QueueFree();
		}
		CurrentLevel = packed.Instantiate();
		LevelContainer.AddChild(CurrentLevel);
	}

	private void MovePlayerToSpawn(string spawnPointName)
	{
		if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
			return;
		foreach (Node node in GetTree().GetNodesInGroup(Groups.SpawnPoints))
		{
			if (node is Node2D spawn && spawn.Name == spawnPointName)
			{
				player.GlobalPosition = spawn.GlobalPosition;
				player.GetNodeOrNull<Camera2D>("Camera2D")?.ResetSmoothing();
				return;
			}
		}
		GD.PushWarning($"SceneManager: spawn point \"{spawnPointName}\" not found.");
	}

	private async Task Fade(float targetAlpha)
	{
		Tween tween = CreateTween();
		tween.TweenProperty(_fade, "modulate:a", targetAlpha, FadeSeconds);
		await ToSignal(tween, Tween.SignalName.Finished);
	}
}
