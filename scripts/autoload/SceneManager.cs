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

    /// <summary>Load a level scene and move the player to the named spawn point (if any).</summary>
    public async void ChangeLevel(string scenePath, string spawnPointName = "")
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
        await Fade(0f);

        IsChanging = false;
    }

    /// <summary>Reload the checkpoint level and put the player at the checkpoint with full health.</summary>
    public async void RespawnAtCheckpoint()
    {
        GameState state = GameState.Instance;
        if (IsChanging || string.IsNullOrEmpty(state.CheckpointScene))
            return;
        IsChanging = true;

        await Fade(1f);
        LoadLevel(state.CheckpointScene);
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player)
            player.GlobalPosition = state.CheckpointPosition;
        state.SetHealth(state.MaxHealth);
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
