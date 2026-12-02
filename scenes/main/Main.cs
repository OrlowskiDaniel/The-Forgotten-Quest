using Godot;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest;

/// <summary>Entry scene. Owns the LevelContainer (swapped by SceneManager) and the UI layer.</summary>
public partial class Main : Node
{
    /// <summary>Level loaded on start. Set this to the test level once it exists.</summary>
    [Export(PropertyHint.File, "*.tscn")] public string FirstLevel { get; set; } = "";

    public override void _Ready()
    {
        SceneManager.Instance.LevelContainer = GetNode("LevelContainer");

        if (!string.IsNullOrEmpty(FirstLevel))
        {
            GetNode<CanvasItem>("UI/SetupLabel").Visible = false;
            SceneManager.Instance.ChangeLevel(FirstLevel);
        }
    }
}
