namespace TheForgottenQuest.Utils;

/// <summary>
/// Bit values for the 2D physics layers named in Project Settings → Layer Names.
/// Combine with | when setting CollisionLayer / CollisionMask from code.
/// </summary>
public static class CollisionLayers
{
    public const uint World = 1u << 0;          // layer 1
    public const uint Player = 1u << 1;         // layer 2
    public const uint Enemies = 1u << 2;        // layer 3
    public const uint PlayerHitbox = 1u << 3;   // layer 4
    public const uint EnemyHitbox = 1u << 4;    // layer 5
    public const uint PlayerHurtbox = 1u << 5;  // layer 6
    public const uint EnemyHurtbox = 1u << 6;   // layer 7
    public const uint Interactables = 1u << 7;  // layer 8
}
