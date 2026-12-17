using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Levels;
using TheForgottenQuest.StateMachines;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;
using TheForgottenQuest.Weapons;

namespace TheForgottenQuest.Actors;

/// <summary>
/// The player body. Holds movement tuning and helpers; the actual behaviour lives in the states
/// (scenes/actors/player/states/). The node origin is at the player's feet.
/// </summary>
public partial class Player : CharacterBody2D
{
    // Starting values: see vault doc "07 - Balance & Tuning Sheet".
    [ExportGroup("Movement")]
    [Export] public float RunSpeed { get; set; } = 120f;
    [Export] public float Acceleration { get; set; } = 900f;
    [Export] public float Friction { get; set; } = 1200f;
    [Export] public float AirControl { get; set; } = 0.8f;
    [Export] public float MaxFallSpeed { get; set; } = 420f;

    [ExportGroup("Jump")]
    [Export] public float JumpVelocity { get; set; } = -300f;
    [Export] public float JumpCutMultiplier { get; set; } = 0.5f;
    [Export] public float CoyoteTime { get; set; } = 0.10f;
    [Export] public float JumpBufferTime { get; set; } = 0.10f;

    [ExportGroup("Dash")]
    [Export] public float DashSpeed { get; set; } = 260f;
    [Export] public float DashTime { get; set; } = 0.22f;
    [Export] public float DashCooldown { get; set; } = 0.6f;

    [ExportGroup("Combat")]
    [Export] public float KnockbackTaken { get; set; } = 150f;
    /// <summary>Used when no weapon is equipped (the player can't attack before finding the stick).</summary>
    [Export] public float DefaultAttackCooldown { get; set; } = 0.35f;
    /// <summary>Fallback when an attack animation has no "hit" frames in hand_poses.json.</summary>
    [Export] public int AttackActiveFrame { get; set; } = 2;
    [Export] public int AttackActiveFrames { get; set; } = 1;
    /// <summary>Press attack again within this time after a swing to continue the 3-hit combo.</summary>
    [Export] public float ComboWindow { get; set; } = 0.45f;
    /// <summary>Per-frame hand positions of the sprite (weapon in hand, attack hit frames).</summary>
    [Export(PropertyHint.File, "*.json")] public string HandPosesPath { get; set; } = "res://resources/player/hand_poses.json";
    /// <summary>Input stays locked this long after a dialogue closes, so the closing key press doesn't also jump/re-talk.</summary>
    [Export] public float DialogueUnlockDelay { get; set; } = 0.15f;

    // Defaults used when the held WeaponData leaves SwingSound / HitSound empty.
    [ExportGroup("Attack effects")]
    [Export] public AudioStream SwingSwordSound { get; set; }
    [Export] public AudioStream SwingHeavySound { get; set; }
    [Export] public AudioStream SwingThrustSound { get; set; }
    [Export] public AudioStream SwingFistSound { get; set; }
    [Export] public AudioStream HitBladeSound { get; set; }
    [Export] public AudioStream HitHeavySound { get; set; }
    [Export] public AudioStream HitFistSound { get; set; }
    /// <summary>Strip played where a hit lands (square frames).</summary>
    [Export] public Texture2D HitSparkTexture { get; set; }
    /// <summary>Game time nearly stops this long when a hit lands, so the hit reads as heavy.</summary>
    [Export] public float HitStopTime { get; set; } = 0.06f;
    /// <summary>Camera shake on a landed hit, in pixels (heavy weapons shake twice as much).</summary>
    [Export] public float HitShake { get; set; } = 2f;

    [ExportGroup("Items & levelling")]
    /// <summary>Strip played around the player when eating/drinking (tinted with the item's EffectColor).</summary>
    [Export] public Texture2D UseItemEffect { get; set; }
    [Export] public int UseItemEffectFrames { get; set; } = 12;
    [Export] public AudioStream EatSound { get; set; }
    [Export] public AudioStream CannotSound { get; set; }
    [Export] public Texture2D LevelUpEffect { get; set; }
    /// <summary>Frames in the LevelUpEffect strip (its frames aren't square).</summary>
    [Export] public int LevelUpEffectFrames { get; set; } = 8;
    [Export] public AudioStream LevelUpSound { get; set; }
    /// <summary>Seconds between two uses of food (so holding the key doesn't eat the whole stack).</summary>
    [Export] public float UseItemCooldown { get; set; } = 0.4f;

    [ExportGroup("Gear effects")]
    /// <summary>Windrunner Boots: dust + wind kicked up behind the feet while running fast.</summary>
    [Export] public Texture2D WindStepEffect { get; set; }
    [Export] public int WindStepFrames { get; set; } = 12;
    [Export] public float WindStepInterval { get; set; } = 0.2f;
    [Export] public AudioStream WindGustSound { get; set; }
    /// <summary>Fading copies of the hero left behind while running fast.</summary>
    [Export] public Color AfterimageColor { get; set; } = new(0.55f, 1f, 0.75f, 0.45f);
    /// <summary>Cloudstep Boots: the cloud puff under the feet on an air jump.</summary>
    [Export] public Texture2D AirJumpEffect { get; set; }
    [Export] public int AirJumpFrames { get; set; } = 12;
    [Export] public AudioStream AirJumpSound { get; set; }
    /// <summary>Air jumps are a little weaker than the ground jump.</summary>
    [Export] public float AirJumpMultiplier { get; set; } = 0.9f;
    /// <summary>Warden's Aegis: shield bursting when it blocks, glints while ready, a pop when it is back.</summary>
    [Export] public Texture2D WardBlockEffect { get; set; }
    [Export] public int WardBlockFrames { get; set; } = 12;
    [Export] public Texture2D WardReadyEffect { get; set; }
    [Export] public int WardReadyFrames { get; set; } = 24;
    [Export] public Texture2D WardRechargeEffect { get; set; }
    [Export] public int WardRechargeFrames { get; set; } = 12;
    [Export] public AudioStream WardBlockSound { get; set; }
    [Export] public AudioStream WardRechargeSound { get; set; }

    [ExportGroup("Poison")]
    /// <summary>Seconds between two poison ticks (1 damage each). Poison never takes the last health point.</summary>
    [Export] public float PoisonTickTime { get; set; } = 1.5f;
    [Export] public Color PoisonTint { get; set; } = new(0.6f, 1f, 0.45f);

    public static readonly StringName AnimIdle = "idle";
    public static readonly StringName AnimRun = "run";
    public static readonly StringName AnimJump = "jump";
    public static readonly StringName AnimFall = "fall";
    public static readonly StringName AnimLand = "land";
    public static readonly StringName AnimAttack1 = "attack_1";
    public static readonly StringName AnimAttack2 = "attack_2";
    public static readonly StringName AnimAttack3 = "attack_3";
    public static readonly StringName AnimAttackThrust = "attack_thrust";
    public static readonly StringName AnimAirAttack = "air_attack";
    public static readonly StringName AnimDash = "dash";
    public static readonly StringName AnimInteract = "interact";
    public static readonly StringName AnimCast = "cast";
    /// <summary>Bows: arm held out still while the string is drawn (HeldItem animates the bow itself).</summary>
    public static readonly StringName AnimShootBow = "shoot_bow";
    public static readonly StringName AnimHurt = "hurt";
    public static readonly StringName AnimDeath = "death";

    public float Gravity { get; private set; }
    /// <summary>1 = facing right, -1 = facing left.</summary>
    public int Facing { get; private set; } = 1;
    /// <summary>True while a dialogue (or cutscene) is running: input is ignored.</summary>
    public bool InputLocked { get; set; }
    public bool CanAttack => GameState.Instance.CurrentWeapon != null && _attackCooldownLeft <= 0;
    public bool CanDash => _dashCooldownLeft <= 0;
    /// <summary>True while the Dash state runs (dash-only walls break).</summary>
    public bool IsDashing => StateMachine?.Current?.Name == (StringName)"Dash";
    public bool IsPoisoned => _poisonLeft > 0;
    /// <summary>Set by Fall when touching the ground; Idle plays the landing animation once.</summary>
    public bool JustLanded { get; set; }
    public HandPoses HandPoses { get; private set; }

    public AnimatedSprite2D Sprite { get; private set; }
    public StateMachine StateMachine { get; private set; }
    public HealthComponent Health { get; private set; }
    public Hurtbox Hurtbox { get; private set; }
    public Hitbox AttackHitbox { get; private set; }
    public HeldItem HeldItem { get; private set; }
    /// <summary>The hitbox that hit us last; Hurt state uses it for the knockback direction.</summary>
    public Hitbox LastHitBy { get; private set; }

    private Area2D _interactArea;
    private Interactable _focused;
    private float _hitboxOffsetX;
    private double _coyoteLeft;
    private double _jumpBufferLeft;
    private double _attackCooldownLeft;
    private int _comboIndex;
    private double _comboTimeLeft;
    private double _dashCooldownLeft;
    private double _unlockTimer;
    private double _useCooldownLeft;
    private ulong _lastLevelUpFrame;
    private Camera2D _camera;
    private float _shakeStrength;
    private double _shakeLeft;
    private double _shakeTime;
    private static bool _hitStopRunning;
    private double _poisonLeft;
    private double _poisonTick;
    // Gear (merchant boots and armour).
    private int _airJumpsLeft;
    private double _stepFxLeft;
    private double _afterimageLeft;
    private double _gustCooldown;
    private bool _wasFast;
    private bool _wardReady;
    private bool _wardWorn;
    private double _wardCooldownLeft;
    private AnimatedSprite2D _wardFx;

    /// <summary>Warden's Aegis: true while the next hit will be blocked.</summary>
    public bool WardReady => _wardReady;
    /// <summary>Seconds until the ward is back (0 when ready or not worn).</summary>
    public double WardCooldownLeft => _wardReady ? 0 : Mathf.Max(0, _wardCooldownLeft);

    public override void _Ready()
    {
        AddToGroup(Groups.Player);
        Gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity");

        Sprite = GetNode<AnimatedSprite2D>("Sprite");
        StateMachine = GetNode<StateMachine>("StateMachine");
        Health = GetNode<HealthComponent>("HealthComponent");
        Hurtbox = GetNode<Hurtbox>("Hurtbox");
        AttackHitbox = GetNode<Hitbox>("AttackHitbox");
        _interactArea = GetNode<Area2D>("InteractArea");

        HandPoses = HandPoses.Load(HandPosesPath);
        HeldItem = GetNode<HeldItem>("HeldItem");
        AddChild(new AimGuide { Name = "AimGuide" });
        HeldItem.SetPoses(HandPoses);
        _camera = GetNodeOrNull<Camera2D>("Camera2D");
        AttackHitbox.HitLanded += OnHitLanded;
        _hitboxOffsetX = AttackHitbox.Position.X;
        SetAttackHitboxActive(false);

        // Health lives in GameState so it survives level changes; the component mirrors it.
        GameState state = GameState.Instance;
        Health.Reset(state.MaxHealth);
        Health.TakeDamage(state.MaxHealth - state.Health);
        Health.HealthChanged += OnHealthChanged;
        Health.Died += OnDied;
        Hurtbox.Hurt += OnHurt;
        Hurtbox.DamageModifier = GameState.Instance.Equipment.Reduce;
        Hurtbox.BlockHit = TryWardBlock;

        EventBus.Instance.DialogueStarted += OnDialogueStarted;
        EventBus.Instance.DialogueEnded += OnDialogueEnded;
        EventBus.Instance.LevelUp += OnLevelUp;
    }

    public override void _ExitTree()
    {
        EventBus.Instance.DialogueStarted -= OnDialogueStarted;
        EventBus.Instance.DialogueEnded -= OnDialogueEnded;
        EventBus.Instance.LevelUp -= OnLevelUp;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_unlockTimer > 0)
        {
            _unlockTimer -= delta;
            if (_unlockTimer <= 0)
                InputLocked = false;
        }

        // Timers shared by all states. The states themselves run from the StateMachine node.
        if (IsOnFloor())
            _coyoteLeft = CoyoteTime;
        else
            _coyoteLeft -= delta;

        _jumpBufferLeft -= delta;
        if (!InputLocked && Input.IsActionJustPressed(InputActions.Jump))
            _jumpBufferLeft = JumpBufferTime;

        _attackCooldownLeft -= delta;
        _comboTimeLeft -= delta;
        _dashCooldownLeft -= delta;
        _useCooldownLeft -= delta;

        UpdateShake(delta);
        UpdatePoison(delta);
        UpdateGear(delta);
        UpdateInteractFocus();
        if (!InputLocked && Input.IsActionJustPressed(InputActions.Interact) && _focused != null && IsOnFloor())
            _focused.Interact();
        if (!InputLocked && Input.IsActionPressed(InputActions.Use) && _useCooldownLeft <= 0)
            TryUseSelectedItem();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (InputLocked)
            return;
        var inventory = GameState.Instance.Inventory;
        for (int i = 0; i < InputActions.WeaponSlots.Length; i++)
        {
            if (@event.IsActionPressed(InputActions.WeaponSlots[i]))
            {
                inventory.Select(i);
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        // Armour in the hand is worn instead of swung: attack puts it on.
        if (@event.IsActionPressed(InputActions.Attack) && inventory.SelectedItem is ArmorData)
        {
            WearSelectedArmor();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event.IsActionPressed(InputActions.WeaponNext))
            inventory.Cycle(1);
        else if (@event.IsActionPressed(InputActions.WeaponPrev))
            inventory.Cycle(-1);
    }

    // ---------- Helpers used by the states ----------

    /// <summary>-1, 0 or 1 from the move keys (0 while input is locked).</summary>
    public float GetMoveInput() =>
        InputLocked ? 0f : Input.GetAxis(InputActions.MoveLeft, InputActions.MoveRight);

    public void ApplyGravity(double delta)
    {
        Vector2 v = Velocity;
        v.Y = Mathf.Min(v.Y + Gravity * (float)delta, MaxFallSpeed);
        Velocity = v;
    }

    /// <summary>Accelerate towards the input direction, or slow down with friction.</summary>
    /// <param name="speedMultiplier">Top speed as a fraction of RunSpeed (attacks only take small steps).</param>
    /// <param name="turn">False keeps the current facing (mid-swing the blade must not flip sides).</param>
    public void ApplyHorizontalMovement(double delta, float controlMultiplier = 1f, float speedMultiplier = 1f, bool turn = true)
    {
        float direction = GetMoveInput();
        Vector2 v = Velocity;
        if (direction != 0f)
        {
            float speed = RunSpeed * GameState.Instance.Equipment.SpeedMultiplier * speedMultiplier;
            v.X = Mathf.MoveToward(v.X, direction * speed, Acceleration * controlMultiplier * (float)delta);
            if (turn)
                SetFacing(direction > 0 ? 1 : -1);
        }
        else
        {
            v.X = Mathf.MoveToward(v.X, 0f, Friction * controlMultiplier * (float)delta);
        }
        Velocity = v;
    }

    public void SetFacing(int direction)
    {
        if (direction == 0 || direction == Facing)
            return;
        Facing = direction;
        Sprite.FlipH = direction < 0;
        AttackHitbox.Position = new Vector2(_hitboxOffsetX * direction, AttackHitbox.Position.Y);
    }

    /// <summary>True (once) if jump was pressed recently and we are on the floor or just left it.</summary>
    public bool TryConsumeJump()
    {
        if (_jumpBufferLeft <= 0 || _coyoteLeft <= 0)
            return false;
        _jumpBufferLeft = 0;
        _coyoteLeft = 0;
        Velocity = new Vector2(Velocity.X, JumpVelocity);
        return true;
    }

    /// <summary>Jump pressed in the air with an air jump left (Cloudstep Boots): jumps again. Coyote time comes first.</summary>
    public bool TryAirJump()
    {
        if (InputLocked || _airJumpsLeft <= 0 || IsOnFloor() || _coyoteLeft > 0
            || !Input.IsActionJustPressed(InputActions.Jump))
            return false;
        _airJumpsLeft--;
        _jumpBufferLeft = 0;
        Velocity = new Vector2(Velocity.X, JumpVelocity * AirJumpMultiplier);
        PlayAirJumpEffect();
        return true;
    }

    public bool WantsAttack() => !InputLocked && Input.IsActionJustPressed(InputActions.Attack) && CanAttack
        && GameState.Instance.Inventory.SelectedItem is not ArmorData;

    /// <summary>Wears the armour in the selected hotbar slot; the piece it replaces goes into that slot.</summary>
    public void WearSelectedArmor()
    {
        GameState state = GameState.Instance;
        int slot = state.Inventory.SelectedSlot;
        if (state.Inventory.TakeSlot(slot)?.Item is not ArmorData armor)
            return;
        ArmorData old = state.Equipment.Equip(armor);
        if (old != null)
            state.Inventory.Add(old);
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested,
            $"Wearing {armor.DisplayName} (defence {state.Equipment.TotalDefense})");
    }

    public bool WantsDash() => !InputLocked && Input.IsActionJustPressed(InputActions.Dash) && CanDash;

    /// <summary>Use held with a tool in hand while standing: keep chopping / mining (ToolUse state).</summary>
    public bool WantsToolUse() => !InputLocked && Input.IsActionPressed(InputActions.Use) && IsOnFloor()
        && GameState.Instance.CurrentWeapon is ToolData;

    /// <summary>True while Use is still held and the hand still holds a tool (ToolUse keeps looping).</summary>
    public bool KeepsToolUse() => !InputLocked && Input.IsActionPressed(InputActions.Use)
        && GameState.Instance.CurrentWeapon is ToolData;

    // ---------- Using items (right mouse) ----------

    /// <summary>Eats food or places a placeable from the selected hotbar slot. Tools are handled by the states.</summary>
    private void TryUseSelectedItem()
    {
        switch (GameState.Instance.Inventory.SelectedItem)
        {
            case ConsumableData food:
                _useCooldownLeft = UseItemCooldown;
                Eat(food);
                break;
            case PlaceableData placeable when Input.IsActionJustPressed(InputActions.Use):
                _useCooldownLeft = UseItemCooldown;
                Place(placeable);
                break;
        }
    }

    private void Eat(ConsumableData food)
    {
        bool cures = food.CuresPoison && IsPoisoned;
        if (food.CuresPoison && !IsPoisoned && food.HealAmount <= 0)
        {
            if (Input.IsActionJustPressed(InputActions.Use))
            {
                AudioManager.Instance.PlaySfx(CannotSound);
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "You're not poisoned");
            }
            return;
        }
        if (!cures && food.HealAmount > 0 && Health.Current >= Health.MaxHealth)
        {
            if (Input.IsActionJustPressed(InputActions.Use))
            {
                AudioManager.Instance.PlaySfx(CannotSound);
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "You're already at full health");
            }
            return;
        }
        GameState.Instance.Inventory.ConsumeSelected();
        if (cures)
            CurePoison();
        Health.Heal(food.HealAmount);
        AudioManager.Instance.PlaySfx(food.UseSound ?? EatSound);
        OneShotEffect heal = OneShotEffect.Spawn(this, UseItemEffect, GlobalPosition + new Vector2(0, -28), 24f, false, 0.5f,
            Colors.White.Lerp(food.EffectColor, 0.5f), 0f, UseItemEffectFrames);
        if (heal != null)
            heal.ZIndex = ZIndex - 1; // behind the player, so the player stays visible
        Tween flash = CreateTween();
        Sprite.SelfModulate = food.EffectColor;
        flash.TweenProperty(Sprite, "self_modulate", Colors.White, 0.35);
    }

    private void Place(PlaceableData placeable)
    {
        if (!IsOnFloor() || SceneManager.Instance.CurrentLevel is not Level level
            || ResourceLoader.Load<PackedScene>(placeable.ScenePath) is not { } scene)
            return;
        Vector2 target = GlobalPosition + new Vector2(Facing * placeable.PlaceDistance, 0);
        if (!level.TryFindPlacement(this, target, placeable.Footprint, out Vector2 spot))
        {
            AudioManager.Instance.PlaySfx(CannotSound);
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Can't place that here");
            return;
        }
        GameState.Instance.Inventory.ConsumeSelected();
        level.Place(scene, spot);
        AudioManager.Instance.PlaySfx(placeable.PlaceSound);
    }

    public void StartDashCooldown() => _dashCooldownLeft = DashCooldown;

    // ---------- Poison ----------

    /// <summary>Poisons the player for at least this many seconds (poisonous water, spider bites).</summary>
    public void ApplyPoison(float seconds)
    {
        if (seconds <= 0 || Health.IsDead)
            return;
        if (!IsPoisoned)
        {
            _poisonTick = PoisonTickTime;
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "You are poisoned! An antidote cures it");
        }
        _poisonLeft = Mathf.Max(_poisonLeft, seconds);
    }

    public void CurePoison()
    {
        _poisonLeft = 0;
        Sprite.SelfModulate = Colors.White;
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "The poison is gone");
    }

    private void UpdatePoison(double delta)
    {
        if (_poisonLeft <= 0)
            return;
        _poisonLeft -= delta;
        _poisonTick -= delta;
        // Pulse green while poisoned.
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() / 180f);
        Sprite.SelfModulate = _poisonLeft > 0 ? Colors.White.Lerp(PoisonTint, 0.4f + 0.4f * pulse) : Colors.White;
        if (_poisonTick > 0 || Health.IsDead)
            return;
        _poisonTick = PoisonTickTime;
        if (Health.Current > 1)
            Health.TakeDamage(1);
    }

    /// <summary>
    /// Picks the attack animation for the held item: in the air a spin slash; swords chain a 3-hit
    /// combo (slash, back-slash, overhead finisher); axes/hammers/pickaxes chop; daggers/spears thrust.
    /// </summary>
    public StringName StartAttack()
    {
        WeaponData weapon = GameState.Instance.CurrentWeapon;
        _attackCooldownLeft = weapon?.Cooldown ?? DefaultAttackCooldown;
        AttackHitbox.ApplyWeapon(weapon);
        AttackHitbox.Damage += GameState.Instance.DamageBonus;

        // Staffs cast their spell, bows loose an arrow (PlayerAttack fires it on the ReleaseFrame).
        if (weapon is StaffData staff)
            return staff.IsBow && Sprite.SpriteFrames.HasAnimation(AnimShootBow) ? AnimShootBow : AnimCast;
        if (!IsOnFloor())
            return AnimAirAttack;
        switch (weapon?.Style ?? AttackStyle.Swing)
        {
            case AttackStyle.Chop:
                return AnimAttack3;
            case AttackStyle.Thrust:
                return AnimAttackThrust;
        }

        _comboIndex = _comboTimeLeft > 0 ? (_comboIndex + 1) % 3 : 0;
        return _comboIndex switch { 0 => AnimAttack1, 1 => AnimAttack2, _ => AnimAttack3 };
    }

    /// <summary>Prepares one swing of the held tool (ToolUse state): damage + level bonus, the chop animation.</summary>
    public StringName StartToolSwing()
    {
        WeaponData tool = GameState.Instance.CurrentWeapon;
        AttackHitbox.ApplyWeapon(tool);
        AttackHitbox.Damage += GameState.Instance.DamageBonus;
        return AnimAttack3;
    }

    /// <summary>Swing whoosh for the held item (its own sound, else the default for its Style).</summary>
    public void PlaySwingSound()
    {
        WeaponData weapon = GameState.Instance.CurrentWeapon;
        if (weapon is StaffData)
            return; // the cast sound plays when the spell leaves the hand
        AudioStream sound = weapon?.SwingSound ?? (weapon?.Style switch
        {
            null => SwingFistSound,
            AttackStyle.Chop => SwingHeavySound,
            AttackStyle.Thrust => SwingThrustSound,
            _ => SwingSwordSound,
        });
        AudioManager.Instance.PlaySfx(sound);
    }

    /// <summary>Fires the staff's spell from the player's hand towards the mouse cursor.</summary>
    public void CastSpell(StaffData staff)
    {
        FaceAim();
        Vector2 direction = GetAimDirection();
        Vector2 origin = GetSpellOrigin(direction);
        if (staff.IsBow)
        {
            // Arrows leave from the bow in the hand, straight at the cursor.
            origin = HeldItem.GripGlobalPosition;
            Vector2 toMouse = GetGlobalMousePosition() - origin;
            direction = toMouse.LengthSquared() < 36f ? new Vector2(Facing, 0) : toMouse.Normalized();
        }
        Projectile.Fire(this, staff, origin, direction, staff.Damage + GameState.Instance.DamageBonus);
        AudioManager.Instance.PlaySfx(staff.CastSound);
    }

    /// <summary>Chest height: spells are aimed from here.</summary>
    public Vector2 AimPivot => GlobalPosition + new Vector2(0, -30);

    /// <summary>Unit vector from the chest to the mouse cursor (straight ahead if the cursor is on top of him).</summary>
    public Vector2 GetAimDirection()
    {
        Vector2 toMouse = GetGlobalMousePosition() - AimPivot;
        return toMouse.LengthSquared() < 36f ? new Vector2(Facing, 0) : toMouse.Normalized();
    }

    /// <summary>Where a spell aimed along direction leaves the hand.</summary>
    public Vector2 GetSpellOrigin(Vector2 direction) => AimPivot + direction * 18f;

    /// <summary>Turn towards the mouse cursor (used when casting).</summary>
    public void FaceAim()
    {
        float dx = GetGlobalMousePosition().X - GlobalPosition.X;
        if (Mathf.Abs(dx) > 2f)
            SetFacing(dx > 0 ? 1 : -1);
    }

    /// <summary>Called when a swing ends: the next attack within ComboWindow continues the combo.</summary>
    public void OpenComboWindow() => _comboTimeLeft = ComboWindow;

    /// <summary>Is the attack hitbox on during this frame of this animation?</summary>
    public bool IsHitFrame(StringName animation, int frame)
    {
        Vector2I hit = HandPoses.GetHitFrames(animation);
        if (hit.X < 0)
            hit = new Vector2I(AttackActiveFrame, AttackActiveFrame + AttackActiveFrames - 1);
        return frame >= hit.X && frame <= hit.Y;
    }

    public void SetAttackHitboxActive(bool active) => AttackHitbox.SetDeferred(Area2D.PropertyName.Monitoring, active);

    public void Play(StringName animation)
    {
        if (Sprite.Animation != animation || !Sprite.IsPlaying())
            Sprite.Play(animation);
    }

    // ---------- Interaction ----------

    private void UpdateInteractFocus()
    {
        Interactable nearest = null;
        float best = float.MaxValue;
        if (!InputLocked)
        {
            foreach (Area2D area in _interactArea.GetOverlappingAreas())
            {
                if (area is not Interactable { Enabled: true } interactable)
                    continue;
                float distance = GlobalPosition.DistanceSquaredTo(interactable.GlobalPosition);
                if (distance < best)
                {
                    best = distance;
                    nearest = interactable;
                }
            }
        }

        if (nearest == _focused)
            return;
        if (IsInstanceValid(_focused))
            _focused.SetFocused(false);
        _focused = nearest;
        _focused?.SetFocused(true);
    }

    // ---------- Signal handlers ----------

    private void OnDialogueStarted()
    {
        _unlockTimer = 0;
        InputLocked = true;
        Velocity = new Vector2(0, Velocity.Y);
    }

    private void OnDialogueEnded() => _unlockTimer = DialogueUnlockDelay;

    private void OnHealthChanged(int current, int max) => GameState.Instance.SetHealth(current);

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete && Hurtbox != null)
        {
            Hurtbox.DamageModifier = null;
            Hurtbox.BlockHit = null;
        }
    }

    private void OnLevelUp(int level)
    {
        // GameState raised max health and refilled it; the component must follow.
        Health.Reset(GameState.Instance.MaxHealth);
        // Several levels from one big XP reward: one effect and sound is enough.
        if (_lastLevelUpFrame != Engine.GetProcessFrames())
        {
            _lastLevelUpFrame = Engine.GetProcessFrames();
            AudioManager.Instance.PlaySfx(LevelUpSound, false);
            OneShotEffect aura = OneShotEffect.Spawn(this, LevelUpEffect, GlobalPosition + new Vector2(0, -40), 16f, false, 0.7f,
                null, 0f, LevelUpEffectFrames);
            if (aura != null)
                aura.ZIndex = ZIndex - 1;
        }
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested,
            $"Level up! Level {level}: max health {GameState.Instance.MaxHealth}");
    }

    private void OnHurt(Hitbox hitbox)
    {
        LastHitBy = hitbox;
        MusicDirector.ReportCombatIfAny();
        if (!Health.IsDead)
            StateMachine.TransitionTo("Hurt");
    }

    private void OnDied() => StateMachine.TransitionTo("Dead");

    // ---------- Hit feedback ----------

    private void OnHitLanded(Hurtbox hurtbox)
    {
        WeaponData weapon = GameState.Instance.CurrentWeapon;
        // Tools (pickaxes, shovels…) are for calm mining: small spark, soft shake, barely any freeze.
        bool tool = weapon is ToolData;
        bool heavy = weapon?.Style == AttackStyle.Chop && !tool;

        AudioStream sound = weapon?.HitSound ?? (weapon == null ? HitFistSound : heavy ? HitHeavySound : HitBladeSound);
        AudioManager.Instance.PlaySfx(sound);

        // Spark halfway between the swing and the target's body, tinted like the weapon's trail.
        Vector2 target = hurtbox.GlobalPosition;
        if (hurtbox.GetChildCount() > 0 && hurtbox.GetChild(0) is Node2D shape)
            target = shape.GlobalPosition;
        Vector2 at = AttackHitbox.GlobalPosition.Lerp(target, 0.6f);
        Color tint = weapon == null ? Colors.White : weapon.TrailColor with { A = 1f };
        OneShotEffect.Spawn(this, HitSparkTexture, at, 30f, Facing < 0, heavy ? 0.8f : tool ? 0.45f : 0.6f,
            Colors.White.Lerp(tint, 0.5f), (float)GD.RandRange(-0.3, 0.3));
        ApplyWeaponElement(weapon, hurtbox, at);

        Shake(heavy ? HitShake * 2f : tool ? HitShake * 0.5f : HitShake, 0.15f);
        HitStop(heavy ? HitStopTime * 1.5f : tool ? HitStopTime * 0.5f : HitStopTime);
    }

    /// <summary>Shakes the player camera for a moment (strength in pixels).</summary>
    public void Shake(float strength, float seconds)
    {
        if (strength < _shakeStrength * (float)(_shakeLeft / Mathf.Max(_shakeTime, 0.001)))
            return;
        _shakeStrength = strength;
        _shakeLeft = _shakeTime = seconds;
    }

    private void UpdateShake(double delta)
    {
        if (_camera == null)
            return;
        if (_shakeLeft <= 0)
        {
            _camera.Offset = Vector2.Zero;
            return;
        }
        _shakeLeft -= delta;
        float strength = _shakeStrength * (float)Mathf.Max(_shakeLeft / _shakeTime, 0);
        _camera.Offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * strength;
    }

    /// <summary>Freezes the game for a few frames (real time), the classic "hit pause".</summary>
    private async void HitStop(float seconds)
    {
        if (_hitStopRunning || seconds <= 0)
            return;
        _hitStopRunning = true;
        Engine.TimeScale = 0.05;
        SceneTreeTimer timer = GetTree().CreateTimer(seconds, true, false, true);
        await ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
        Engine.TimeScale = 1.0;
        _hitStopRunning = false;
    }
}
