using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Levels;

namespace TheForgottenQuest.Objects;

/// <summary>
/// While the player stands inside this area the level's MusicDirector plays Music instead of the
/// day/night/fight music (a house, the campfire, a safe village square). Layer: none, mask: player.
/// Give it a CollisionShape2D child.
/// </summary>
public partial class MusicZone : Area2D
{
    [Export] public AudioStream Music { get; set; }
    /// <summary>When zones overlap the highest priority wins.</summary>
    [Export] public int MusicPriority { get; set; }

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = Utils.CollisionLayers.Player;
        Monitorable = false;
        BodyEntered += body =>
        {
            if (body is Player)
                MusicDirector.Current?.EnterZone(this);
        };
        BodyExited += body =>
        {
            if (body is Player)
                MusicDirector.Current?.ExitZone(this);
        };
    }

    public override void _ExitTree() => MusicDirector.Current?.ExitZone(this);
}
