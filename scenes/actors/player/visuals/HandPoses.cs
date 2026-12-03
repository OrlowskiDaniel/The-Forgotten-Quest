using System.Collections.Generic;
using Godot;

namespace TheForgottenQuest.Actors;

/// <summary>Where the near hand is on one frame, in sprite-frame pixels, and which way the held item points.</summary>
public readonly record struct HandPose(Vector2 Hand, float BladeAngleDegrees, bool Behind, bool Hidden);

/// <summary>
/// Per-animation, per-frame hand positions of the player sprite, loaded from a JSON file
/// (resources/player/hand_poses.json). The numbers come from the skeletons the animations were
/// generated from (PixelLab skeleton-v3), so the held weapon follows the fist exactly.
///
/// JSON per animation:
///   "frames": [[wristX, wristY, elbowX, elbowY, shoulderX, shoulderY], ...]  (pixels in the 64x64 frame)
///   "grip": "forearm" (item at a right angle to the forearm, like holding a sword at rest)
///           or "arm" (item continues the shoulder→wrist line, like mid-swing)
///   "offset": degrees added to that angle;  "angles": optional per-frame absolute angles instead
///   "behind": draw the item behind the body;  "hide": no item (hurt, death, climbing)
///   "hit": [first, last] frames the attack hitbox is on (attack animations only)
/// </summary>
public sealed class HandPoses
{
    private sealed class Clip
    {
        public HandPose[] Frames = System.Array.Empty<HandPose>();
        public Vector2I HitFrames = new(-1, -1);
    }

    private readonly Dictionary<StringName, Clip> _clips = new();

    public Vector2 FrameSize { get; private set; } = new(64, 64);

    public static HandPoses Load(string path)
    {
        var poses = new HandPoses();
        if (!FileAccess.FileExists(path))
        {
            GD.PushWarning($"HandPoses: {path} not found, held items will not be drawn.");
            return poses;
        }

        var root = Json.ParseString(FileAccess.GetFileAsString(path)).AsGodotDictionary();
        if (root.TryGetValue("frame_size", out Variant size))
        {
            var s = size.AsGodotArray();
            poses.FrameSize = new Vector2((float)s[0], (float)s[1]);
        }

        foreach (var (name, value) in root["animations"].AsGodotDictionary())
            poses._clips[name.AsString()] = ParseClip(value.AsGodotDictionary());
        return poses;
    }

    public bool TryGet(StringName animation, int frame, out HandPose pose)
    {
        pose = default;
        if (!_clips.TryGetValue(animation, out Clip clip) || clip.Frames.Length == 0)
            return false;
        pose = clip.Frames[Mathf.Clamp(frame, 0, clip.Frames.Length - 1)];
        return true;
    }

    /// <summary>First and last frame on which the attack hitbox is active, or (-1, -1).</summary>
    public Vector2I GetHitFrames(StringName animation) =>
        _clips.TryGetValue(animation, out Clip clip) ? clip.HitFrames : new Vector2I(-1, -1);

    private static Clip ParseClip(Godot.Collections.Dictionary data)
    {
        bool behind = data.TryGetValue("behind", out Variant b) && b.AsBool();
        bool hidden = data.TryGetValue("hide", out Variant h) && h.AsBool();
        bool alongArm = data.TryGetValue("grip", out Variant g) && g.AsString() == "arm";
        float offset = data.TryGetValue("offset", out Variant o) ? (float)o.AsDouble() : 0f;
        Godot.Collections.Array angles = data.TryGetValue("angles", out Variant a) ? a.AsGodotArray() : null;

        var frames = data["frames"].AsGodotArray();
        var clip = new Clip { Frames = new HandPose[frames.Count] };
        for (int i = 0; i < frames.Count; i++)
        {
            var f = frames[i].AsGodotArray();
            var wrist = new Vector2((float)f[0], (float)f[1]);
            var elbow = new Vector2((float)f[2], (float)f[3]);
            var shoulder = new Vector2((float)f[4], (float)f[5]);

            float angle;
            if (angles != null && i < angles.Count)
                angle = (float)angles[i].AsDouble();
            else if (alongArm)
                angle = Mathf.RadToDeg((wrist - shoulder).Angle()) + offset;
            else
                angle = Mathf.RadToDeg((wrist - elbow).Angle()) - 90f + offset;

            clip.Frames[i] = new HandPose(wrist, angle, behind, hidden);
        }

        if (data.TryGetValue("hit", out Variant hit))
        {
            var range = hit.AsGodotArray();
            clip.HitFrames = new Vector2I((int)range[0], (int)range[1]);
        }
        return clip;
    }
}
