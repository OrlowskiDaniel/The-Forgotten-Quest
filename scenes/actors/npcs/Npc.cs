using System.Collections.Generic;
using Godot;
using Godot.Collections;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.UI;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Actors;

/// <summary>
/// A talkable character. Plays its idle animation and turns towards the player when talked to.
///
/// Talking picks a dialogue:
///   - with a Quest: QuestOffer (its GivesQuest starts the quest) → QuestActive while working on it →
///     QuestTurnIn once the objective is done (its CompletesQuest hands it in) → QuestDone afterwards
///     (meeting an NPC for the first time plays FirstDialogue and then the QuestOffer, as one dialogue)
///   - otherwise FirstDialogue the first time, RepeatDialogue afterwards
/// Talking also counts for Talk quests (NpcId).
///
/// Services: an NPC that heals or crafts first opens a ChoiceMenu (Talk / service / Leave).
/// Healing is free and always offered (the nun); crafting opens the CraftingScreen with Recipes.
/// </summary>
public partial class Npc : Node2D
{
    /// <summary>Used for the "talked to" story flag, Talk quests and QuestData.TurnInNpc.</summary>
    [Export] public StringName NpcId { get; set; } = "";
    /// <summary>Title of the choice menu. Empty = the speaker name of the first dialogue.</summary>
    [Export] public string DisplayName { get; set; } = "";
    [Export] public DialogueData FirstDialogue { get; set; }
    /// <summary>Optional. Shown after the first talk; falls back to FirstDialogue.</summary>
    [Export] public DialogueData RepeatDialogue { get; set; }
    /// <summary>Which way the sprite sheet faces when not flipped.</summary>
    [Export] public bool SpriteFacesRight { get; set; } = true;
    [Export] public bool TurnTowardsPlayer { get; set; } = true;
    /// <summary>Height above the feet of the "!" / "?" quest marker.</summary>
    [Export] public float MarkerHeight { get; set; } = 82f;

    [ExportGroup("Quest")]
    [Export] public QuestData Quest { get; set; }
    /// <summary>Explains the job; set its GivesQuest to Quest.</summary>
    [Export] public DialogueData QuestOffer { get; set; }
    /// <summary>"Any luck yet?" while the objective isn't done.</summary>
    [Export] public DialogueData QuestActive { get; set; }
    /// <summary>Thanks + reward; set its CompletesQuest to Quest.</summary>
    [Export] public DialogueData QuestTurnIn { get; set; }
    /// <summary>After the quest. Empty = RepeatDialogue / FirstDialogue.</summary>
    [Export] public DialogueData QuestDone { get; set; }
    /// <summary>Optional: only offer Quest once this quest is completed (else the normal dialogues).</summary>
    [Export] public QuestData RequiresQuest { get; set; }

    [ExportGroup("Services")]
    [Export] public bool OffersHealing { get; set; }
    [Export] public string HealOption { get; set; } = "Ask for healing";
    [Export(PropertyHint.MultilineText)] public string HealLine { get; set; } = "Be healed, child. Walk in the light.";
    [Export(PropertyHint.MultilineText)] public string AlreadyHealthyLine { get; set; } = "You are in good health. Come back whenever you are hurt.";
    [Export] public AudioStream HealSound { get; set; }
    [Export] public Texture2D HealEffect { get; set; }
    [Export] public int HealEffectFrames { get; set; } = 12;
    /// <summary>Played while healing if the SpriteFrames have it (e.g. "pray").</summary>
    [Export] public StringName HealAnimation { get; set; } = "pray";
    [Export] public bool OffersCrafting { get; set; }
    [Export] public string CraftOption { get; set; } = "Craft";
    [Export] public string CraftingTitle { get; set; } = "Crafting";
    [Export] public Array<RecipeData> Recipes { get; set; } = new();
    /// <summary>Merchant: "Buy" opens the CraftingScreen with ShopItems (recipes whose ingredients are coins).</summary>
    [Export] public bool OffersShop { get; set; }
    [Export] public string ShopOption { get; set; } = "Buy";
    [Export] public string ShopTitle { get; set; } = "Shop";
    [Export] public Array<RecipeData> ShopItems { get; set; } = new();
    /// <summary>Coin jingle played on every purchase. Empty = the crafting sound.</summary>
    [Export] public AudioStream BuySound { get; set; }
    /// <summary>Merchant: "Sell valuables" turns every carried item with a SellValue into CoinItem.</summary>
    [Export] public bool OffersSelling { get; set; }
    [Export] public string SellOption { get; set; } = "Sell valuables";
    [Export] public ItemData CoinItem { get; set; }
    [Export] public AudioStream SellSound { get; set; }

    private AnimatedSprite2D _sprite;
    private Interactable _interactable;
    private Label _questMarker;

    public StringName TalkedFlag => $"talked_{NpcId}";

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>("Sprite");
        _interactable = GetNode<Interactable>("Interactable");
        _interactable.Interacted += OnInteracted;
        _sprite.Play();
        _sprite.AnimationFinished += () => _sprite.Play("default");

        if (Quest != null)
        {
            _questMarker = MakeQuestMarker();
            AddChild(_questMarker);
            EventBus.Instance.QuestUpdated += OnQuestChanged;
            EventBus.Instance.QuestCompleted += OnQuestChanged;
            UpdateQuestMarker();
        }
    }

    public override void _ExitTree()
    {
        if (Quest == null)
            return;
        EventBus.Instance.QuestUpdated -= OnQuestChanged;
        EventBus.Instance.QuestCompleted -= OnQuestChanged;
    }

    private string Title => !string.IsNullOrEmpty(DisplayName) ? DisplayName
        : FirstDialogue?.SpeakerName ?? QuestOffer?.SpeakerName ?? "";

    private void OnInteracted()
    {
        FacePlayer();
        if (!OffersHealing && !OffersCrafting && !OffersShop && !OffersSelling)
        {
            Talk();
            return;
        }

        var options = new List<string> { "Talk" };
        var actions = new List<System.Action> { Talk };
        if (OffersHealing)
        {
            options.Add(HealOption);
            actions.Add(Heal);
        }
        if (OffersCrafting)
        {
            options.Add(CraftOption);
            actions.Add(OpenCrafting);
        }
        if (OffersShop)
        {
            options.Add(ShopOption);
            actions.Add(() => CraftingScreen.Instance?.OpenWith(ShopTitle, ShopItems, "Buy", "Bought", BuySound));
        }
        if (OffersSelling)
        {
            options.Add(SellOption);
            actions.Add(SellValuables);
        }
        options.Add("Leave");
        actions.Add(null);
        ChoiceMenu.Instance?.Open(Title, options.ToArray(), i =>
        {
            if (i >= 0 && i < actions.Count)
                actions[i]?.Invoke();
        });
    }

    private void Talk()
    {
        DialogueData dialogue = PickDialogue();
        // First meeting of an NPC with an introduction and a quest: introduce yourself, then ask, in one go.
        if (dialogue != null && dialogue == QuestOffer && FirstDialogue != null
            && !GameState.Instance.StoryFlags.Contains(TalkedFlag))
        {
            dialogue = new DialogueData
            {
                SpeakerName = QuestOffer.SpeakerName,
                Portrait = QuestOffer.Portrait ?? FirstDialogue.Portrait,
                Lines = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(FirstDialogue.Lines, QuestOffer.Lines)),
                GivesQuest = QuestOffer.GivesQuest,
            };
        }
        GameState.Instance.StoryFlags.Add(TalkedFlag);
        if (dialogue != null)
            EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, dialogue);
        QuestManager.Instance.ReportProgress(QuestType.Talk, NpcId);
    }

    private DialogueData PickDialogue()
    {
        QuestManager quests = QuestManager.Instance;
        bool firstTime = !GameState.Instance.StoryFlags.Contains(TalkedFlag);
        DialogueData normal = firstTime || RepeatDialogue == null ? FirstDialogue : RepeatDialogue;

        if (Quest == null || RequiresQuest != null && !quests.IsCompleted(RequiresQuest.Id))
            return normal;
        if (quests.IsCompleted(Quest.Id))
            return QuestDone ?? RepeatDialogue ?? FirstDialogue;
        if (quests.IsObjectiveDone(Quest.Id))
            return QuestTurnIn ?? QuestActive;
        if (quests.IsActive(Quest.Id))
            return QuestActive ?? QuestOffer;
        return QuestOffer ?? normal;
    }

    // ---------- Services ----------

    private void Heal()
    {
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Player player)
            return;
        bool hurt = player.Health.Current < player.Health.MaxHealth;
        if (hurt)
        {
            player.Health.Heal(player.Health.MaxHealth);
            AudioManager.Instance.PlaySfx(HealSound, false);
            OneShotEffect heal = OneShotEffect.Spawn(this, HealEffect, player.GlobalPosition + new Vector2(0, -28), 16f, false, 0.6f,
                null, 0f, HealEffectFrames);
            if (heal != null)
                heal.ZIndex = player.ZIndex - 1;
            if (_sprite.SpriteFrames.HasAnimation(HealAnimation))
                _sprite.Play(HealAnimation);
        }
        Say(hurt ? HealLine : AlreadyHealthyLine);
    }

    private void SellValuables()
    {
        if (CoinItem == null)
            return;
        var inventory = GameState.Instance.Inventory;
        int coins = 0;
        int sold = 0;
        var names = new List<string>();
        for (int i = 0; i < inventory.UsableSize; i++)
        {
            if (inventory.GetSlot(i) is not { } stack || stack.Item.SellValue <= 0 || stack.Item.Key == CoinItem.Key)
                continue;
            coins += stack.Item.SellValue * stack.Count;
            sold += stack.Count;
            if (!names.Contains(stack.Item.DisplayName))
                names.Add(stack.Item.DisplayName);
            inventory.SetSlot(i, null);
        }
        if (sold == 0)
        {
            Say("You've nothing I'd buy, friend. Bring me relics, gems, that sort of thing.");
            return;
        }
        int left = inventory.Add(CoinItem, coins);
        if (left > 0 && GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player && SceneManager.Instance.CurrentLevel != null)
            Objects.Pickup.Spawn(SceneManager.Instance.CurrentLevel, CoinItem, left, player.GlobalPosition + new Vector2(16, 0),
                player.GlobalPosition + new Vector2(0, -20), 1f);
        EventBus.Instance.EmitSignal(EventBus.SignalName.InventoryChanged);
        AudioManager.Instance.PlaySfx(SellSound, false);
        Say($"{string.Join(", ", names)}... Fine pieces! Here: {coins} coins.");
    }

    private void OpenCrafting() => CraftingScreen.Instance?.OpenWith(CraftingTitle, Recipes);

    private void Say(string line)
    {
        var dialogue = new DialogueData
        {
            SpeakerName = FirstDialogue?.SpeakerName ?? Title,
            Portrait = FirstDialogue?.Portrait,
            Lines = new[] { line },
        };
        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, dialogue);
    }

    private void FacePlayer()
    {
        if (TurnTowardsPlayer && GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player)
        {
            bool playerIsRight = player.GlobalPosition.X > GlobalPosition.X;
            _sprite.FlipH = playerIsRight != SpriteFacesRight;
        }
    }

    // ---------- Quest marker ("!" = new quest, "?" = ready to hand in) ----------

    private void OnQuestChanged(StringName _) => UpdateQuestMarker();

    private void UpdateQuestMarker()
    {
        if (_questMarker == null)
            return;
        QuestManager quests = QuestManager.Instance;
        bool locked = RequiresQuest != null && !quests.IsCompleted(RequiresQuest.Id);
        if (locked || quests.IsCompleted(Quest.Id) || quests.IsActive(Quest.Id) && !quests.IsObjectiveDone(Quest.Id))
        {
            _questMarker.Hide();
            return;
        }
        _questMarker.Text = quests.IsActive(Quest.Id) ? "?" : "!";
        _questMarker.Show();
    }

    private Label MakeQuestMarker()
    {
        var label = new Label
        {
            Text = "!",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-8, -MarkerHeight),
            Size = new Vector2(16, 14),
            ZIndex = 5,
        };
        label.AddThemeColorOverride("font_color", new Color("f9c22b"));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 3);
        // Gentle bob so it catches the eye.
        Tween bob = label.CreateTween().SetLoops();
        bob.TweenProperty(label, "position:y", label.Position.Y - 3, 0.5).SetTrans(Tween.TransitionType.Sine);
        bob.TweenProperty(label, "position:y", label.Position.Y, 0.5).SetTrans(Tween.TransitionType.Sine);
        return label;
    }
}
