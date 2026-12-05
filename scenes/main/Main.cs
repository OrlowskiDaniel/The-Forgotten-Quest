using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.UI;

namespace TheForgottenQuest;

/// <summary>
/// Entry scene. Shows the main menu, starts a new run in FirstLevel, and owns the UI layer
/// (HUD, dialogue box, pause menu). SceneManager swaps levels inside LevelContainer.
/// </summary>
public partial class Main : Node
{
    /// <summary>Level loaded by "New Game".</summary>
    [Export(PropertyHint.File, "*.tscn")] public string FirstLevel { get; set; } = "";
    /// <summary>Marker2D (group spawn_points) in FirstLevel where a new game starts.</summary>
    [Export] public string FirstSpawnPoint { get; set; } = "PlayerStart";

    private MainMenu _mainMenu;
    private PauseMenu _pauseMenu;
    private Hud _hud;
    private DialogueBox _dialogueBox;
    private InventoryScreen _inventory;
    private QuestLog _questLog;
    private CraftingScreen _crafting;
    private ChoiceMenu _choiceMenu;

    public override void _Ready()
    {
        SceneManager.Instance.LevelContainer = GetNode("LevelContainer");
        _mainMenu = GetNode<MainMenu>("UI/MainMenu");
        _pauseMenu = GetNode<PauseMenu>("UI/PauseMenu");
        _hud = GetNode<Hud>("UI/Hud");
        _dialogueBox = GetNode<DialogueBox>("UI/DialogueBox");
        _inventory = GetNode<InventoryScreen>("UI/InventoryScreen");
        _questLog = GetNode<QuestLog>("UI/QuestLog");
        _crafting = GetNode<CraftingScreen>("UI/CraftingScreen");
        _choiceMenu = GetNode<ChoiceMenu>("UI/ChoiceMenu");

        _mainMenu.NewGameRequested += StartNewGame;
        _pauseMenu.MainMenuRequested += ReturnToMainMenu;
        ShowMainMenu();
    }

    private void StartNewGame()
    {
        if (string.IsNullOrEmpty(FirstLevel) || SceneManager.Instance.IsChanging)
            return;
        GameState.Instance.ResetRun();
        QuestManager.Instance.Reset();
        DayNight.Instance.Refresh();
        SceneManager.Instance.ChangeLevel(FirstLevel, FirstSpawnPoint, () =>
        {
            _mainMenu.Hide();
            _hud.Show();
            _hud.Refresh();
            _pauseMenu.CanPause = true;
            _inventory.CanOpen = true;
            _questLog.CanOpen = true;
            _crafting.CanOpen = true;
        });
    }

    private void ReturnToMainMenu()
    {
        _inventory.CanOpen = false;
        _questLog.CanOpen = false;
        _crafting.CanOpen = false;
        SceneManager.Instance.UnloadLevel(ShowMainMenu);
    }

    private void ShowMainMenu()
    {
        _pauseMenu.CanPause = false;
        _inventory.CanOpen = false;
        _questLog.CanOpen = false;
        _inventory.ForceClose();
        _questLog.ForceClose();
        _crafting.CanOpen = false;
        _crafting.ForceClose();
        _choiceMenu.Hide();
        _hud.Hide();
        _dialogueBox.Hide();
        _mainMenu.Show();
    }
}
