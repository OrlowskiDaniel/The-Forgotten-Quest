using Godot;

namespace TheForgottenQuest.Vfx;

/// <summary>
/// Plays a horizontal sprite strip once at a position and frees itself. Frames are square
/// (frame size = strip height), the house format for PixelLab VFX exports (assets/art/vfx/).
/// Usage: OneShotEffect.Spawn(this, HitSparkTexture, globalPosition);
/// </summary>
public partial class OneShotEffect : AnimatedSprite2D
{
    private static readonly StringName Anim = "play";

    public static OneShotEffect Spawn(Node context, Texture2D strip, Vector2 globalPosition,
        float fps = 24f, bool flipH = false, float scale = 1f, Color? modulate = null, float rotation = 0f)
    {
        if (strip == null || !context.IsInsideTree())
            return null;
        Node parent = context.GetTree().CurrentScene ?? context.GetTree().Root;
        var effect = new OneShotEffect
        {
            SpriteFrames = FramesFor(strip, fps),
            TextureFilter = TextureFilterEnum.Nearest,
            FlipH = flipH,
            Scale = Vector2.One * scale,
            Rotation = rotation,
            Modulate = modulate ?? Colors.White,
            ZIndex = 20,
        };
        parent.AddChild(effect);
        effect.GlobalPosition = globalPosition;
        effect.AnimationFinished += effect.QueueFree;
        effect.Play(Anim);
        return effect;
    }

    private static SpriteFrames FramesFor(Texture2D strip, float fps)
    {
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        frames.AddAnimation(Anim);
        frames.SetAnimationLoop(Anim, false);
        frames.SetAnimationSpeed(Anim, fps);
        int size = strip.GetHeight();
        int count = Mathf.Max(1, strip.GetWidth() / size);
        for (int i = 0; i < count; i++)
            frames.AddFrame(Anim, new AtlasTexture { Atlas = strip, Region = new Rect2(i * size, 0, size, size) });
        return frames;
    }
}
