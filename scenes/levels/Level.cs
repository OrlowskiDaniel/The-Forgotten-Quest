using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Levels;

/// <summary>An object the player can put down and that remembers which placement it is (chest).</summary>
public interface IPlaced
{
    /// <summary>PlacedObject.Id; set before the node enters the tree.</summary>
    string PlacedId { get; set; }
}

/// <summary>
/// Root script for every level: starts the level music, clamps the player's camera to the level,
/// makes the start position the first checkpoint, tints the world for the time of day and brings
/// back the chests the player placed here.
/// </summary>
public partial class Level : Node2D
{
    /// <summary>Played when the level has no MusicDirector child.</summary>
    [Export] public AudioStream Music { get; set; }
    /// <summary>Camera limits in pixels (left, top, right, bottom).</summary>
    [Export] public Rect2I CameraBounds { get; set; } = new(0, 0, 640, 360);
    /// <summary>Optional dialogue shown once, the first time this level is entered (e.g. waking up).</summary>
    [Export] public DialogueData IntroDialogue { get; set; }
    [Export] public float IntroDelay { get; set; } = 1.0f;
    /// <summary>Indoor levels (houses, caves) don't get darker at night.</summary>
    [Export] public bool UseDayNight { get; set; } = true;

    public static readonly StringName PlacedGroup = "placed_objects";

    private CanvasModulate _tint;
    private Node2D _placedRoot;

    public override void _Ready()
    {
        if (FindChild(nameof(MusicDirector), true, false) is not MusicDirector)
            AudioManager.Instance.PlayMusic(Music);

        if (UseDayNight)
        {
            _tint = new CanvasModulate { Name = "DayNightTint", Color = DayNight.Instance.Tint };
            AddChild(_tint);
        }
        RestorePlacedObjects();

        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;

        if (player.GetNodeOrNull<Camera2D>("Camera2D") is { } camera)
        {
            camera.LimitLeft = CameraBounds.Position.X;
            camera.LimitTop = CameraBounds.Position.Y;
            camera.LimitRight = CameraBounds.End.X;
            camera.LimitBottom = CameraBounds.End.Y;
            camera.ResetSmoothing();
        }

        GameState state = GameState.Instance;
        if (string.IsNullOrEmpty(state.CheckpointScene))
        {
            state.CheckpointScene = SceneFilePath;
            state.CheckpointPosition = player.GlobalPosition;
        }

        StringName introFlag = $"intro_{SceneFilePath}";
        if (IntroDialogue != null && !state.StoryFlags.Contains(introFlag))
        {
            state.StoryFlags.Add(introFlag);
            GetTree().CreateTimer(IntroDelay).Timeout += () =>
            {
                if (IsInsideTree())
                    EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, IntroDialogue);
            };
        }
    }

    public override void _Process(double delta)
    {
        if (_tint != null)
            _tint.Color = DayNight.Instance.Tint;
    }

    // ---------- Placing objects (chests) ----------

    /// <summary>
    /// Finds a spot on the ground near target for something Footprint pixels wide: there must be
    /// floor below, no wall between the player and the spot, and no other placed object too close.
    /// </summary>
    public bool TryFindPlacement(Node2D player, Vector2 target, float footprint, out Vector2 spot)
    {
        spot = target;
        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;

        // Wall in the way? Cast at waist height from the player to the spot.
        var across = PhysicsRayQueryParameters2D.Create(player.GlobalPosition + new Vector2(0, -10),
            target + new Vector2(Mathf.Sign(target.X - player.GlobalPosition.X) * footprint * 0.5f, -10), CollisionLayers.World);
        if (space.IntersectRay(across).Count > 0)
            return false;

        // Floor below the spot (not more than a step up or down from the player's feet).
        var down = PhysicsRayQueryParameters2D.Create(target + new Vector2(0, -12), target + new Vector2(0, 20), CollisionLayers.World);
        var hit = space.IntersectRay(down);
        if (hit.Count == 0)
            return false;
        spot = ((Vector2)hit["position"]).Round();

        foreach (Node node in GetTree().GetNodesInGroup(PlacedGroup))
            if (node is Node2D other && Mathf.Abs(other.GlobalPosition.X - spot.X) < footprint && Mathf.Abs(other.GlobalPosition.Y - spot.Y) < 16)
                return false;
        return true;
    }

    /// <summary>Puts a new object into this level and remembers it in GameState.</summary>
    public Node2D Place(PackedScene scene, Vector2 globalPosition)
    {
        var placed = new PlacedObject(System.Guid.NewGuid().ToString("N"), SceneFilePath, scene.ResourcePath, globalPosition);
        GameState.Instance.PlacedObjects.Add(placed);
        return Spawn(scene, placed);
    }

    /// <summary>Takes a placed object out of the level for good (picked back up).</summary>
    public static void Unplace(Node2D node, string placedId)
    {
        GameState state = GameState.Instance;
        state.PlacedObjects.RemoveAll(p => p.Id == placedId);
        state.Chests.Remove(placedId);
        node.QueueFree();
    }

    private void RestorePlacedObjects()
    {
        foreach (PlacedObject placed in GameState.Instance.PlacedObjects)
        {
            if (placed.LevelPath != SceneFilePath)
                continue;
            if (GD.Load<PackedScene>(placed.ScenePath) is { } scene)
                Spawn(scene, placed);
        }
    }

    private Node2D Spawn(PackedScene scene, PlacedObject placed)
    {
        if (_placedRoot == null)
        {
            _placedRoot = new Node2D { Name = "PlacedObjects", ZIndex = -1 }; // behind the player
            AddChild(_placedRoot);
        }
        var node = scene.Instantiate<Node2D>();
        if (node is IPlaced p)
            p.PlacedId = placed.Id;
        node.AddToGroup(PlacedGroup);
        _placedRoot.AddChild(node);
        node.GlobalPosition = placed.Position;
        return node;
    }
}
