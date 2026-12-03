using Godot;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest.Utils;

/// <summary>Plays the menu sounds for every button and slider under a root Control.</summary>
public static class UiAudio
{
    private static readonly AudioStream Move = GD.Load<AudioStream>("res://assets/audio/sfx/interface_sounds/click_002.ogg");
    private static readonly AudioStream Confirm = GD.Load<AudioStream>("res://assets/audio/sfx/interface_sounds/confirmation_002.ogg");
    private static readonly AudioStream Back = GD.Load<AudioStream>("res://assets/audio/sfx/interface_sounds/back_002.ogg");

    public static void PlayMove() => AudioManager.Instance.PlaySfx(Move, false);
    public static void PlayConfirm() => AudioManager.Instance.PlaySfx(Confirm, false);
    public static void PlayBack() => AudioManager.Instance.PlaySfx(Back, false);

    /// <summary>Hook focus/hover and press sounds into all BaseButtons and Sliders below root.</summary>
    public static void Wire(Node root)
    {
        foreach (Node child in root.FindChildren("*", "", true, false))
        {
            if (child is BaseButton button)
            {
                button.FocusEntered += PlayMove;
                button.MouseEntered += () => button.GrabFocus();
                if (button.Name.ToString().Contains("Back"))
                    button.Pressed += PlayBack;
                else
                    button.Pressed += PlayConfirm;
            }
            else if (child is Slider slider)
            {
                slider.FocusEntered += PlayMove;
                slider.MouseEntered += () => slider.GrabFocus();
            }
        }
    }
}
