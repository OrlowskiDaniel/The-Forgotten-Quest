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

    [ExportGroup("Darkness")]
    /// <summary>Multiplied into the day/night tint: a gloomy forest is never fully bright.</summary>
    [Export] public Color AmbientTint { get; set; } = Colors.White;
    /// <summary>Tint inside a DarkZone at full strength (multiplied in too).</summary>
    [Export] public Color DarkZoneTint { get; set; } = new(0.12f, 0.12f, 0.2f);
    /// <summary>Give the player a soft light of their own (dark levels).</summary>
    [Export] public bool PlayerLight { get; set; }
    [Export] public Color PlayerLightColor { get; set; } = new(1f, 0.85f, 0.6f);
    [Export] public int PlayerLightRadius { get; set; } = 110;
    /// <summary>Player light energy: base, plus this much more at night or deep in a DarkZone.</summary>
    [Export] public Vector2 PlayerLightEnergy { get; set; } = new(0.35f, 0.75f);

    public static readonly StringName PlacedGroup = "placed_objects";

    private CanvasModulate _tint;
    private Node2D _placedRoot;
    private PointLight2D _playerLight;
    private float _darkness;

    public override void _Ready()
    {
        if (FindChild(nameof(MusicDirector), true, false) is not MusicDirector)
            AudioManager.Instance.PlayMusic(Music);

        if (UseDayNight || AmbientTint != Colors.White || PlayerLight)
        {
            _tint = new CanvasModulate { Name = "DayNightTint", Color = CurrentTint() };
            AddChild(_tint);
        }
        RestorePlacedObjects();

        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;

        if (PlayerLight)
        {
            _playerLight = new PointLight2D
            {
                Name = "PlayerLight",
                Texture = MakeLightTexture(PlayerLightRadius),
                Color = PlayerLightColor,
                Position = new Vector2(0, -26),
                BlendMode = Light2D.BlendModeEnum.Add,
                Energy = PlayerLightEnergy.X,
            };
            player.AddChild(_playerLight);
        }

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
        // Ease in and out of dark zones instead of snapping.
        _darkness = Mathf.MoveToward(_darkness, DarkZone.CurrentDarkness, (float)delta * 1.5f);
        if (_tint != null)
            _tint.Color = CurrentTint();
        if (_playerLight != null && IsInstanceValid(_playerLight))
        {
            float night = UseDayNight ? DayNight.Instance.NightAmount : 0f;
            _playerLight.Energy = PlayerLightEnergy.X + PlayerLightEnergy.Y * Mathf.Max(night, _darkness);
        }
    }

    private Color CurrentTint()
    {
        Color tint = UseDayNight ? DayNight.Instance.Tint : Colors.White;
        tint *= AmbientTint;
        return tint * Colors.White.Lerp(DarkZoneTint, _darkness);
    }

    public static GradientTexture2D MakeLightTexture(int radius)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1, 1, 1, 0));
        gradient.AddPoint(0.45f, new Color(1, 1, 1, 0.5f));
        return new GradientTexture2D
        {
            Gradient = gradient,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = radius * 2,
            Height = radius * 2,
        };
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
