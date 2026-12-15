using Godot;

namespace SakugaEngine.UI
{
    public partial class MainMenu : Control
    {
        [Export] private MainMenuManager Manager;
        [Export] private Button firstButton;

        private Button lastButton;

        public override void _Ready()
        {
            base._Ready();
            //The main menu had no type of its own: its buttons fell back to Godot's default font
            //at whatever size the scene happened to carry. They take the game's plate type now.
            foreach (Node node in FindChildren("", "Button", true, false))
                if (node is Button button) MenuSkin.PlateText(button, MenuSkin.Cream);
            firstButton.GrabFocus();

            AudioManager.Instance.PlayAnnouncerClip(0);
        }

        public void GoTo()
        {
            Visible = true;
            firstButton.GrabFocus();
        }

        public void _OnOnlineButtonPressed()
        {
            Manager.matchSettings.SelectedMode = 2;
            Manager.matchSettings.P2SelectedDevice = -1;
            Visible = false;
            Manager.inputMenu.GoTo();
            AudioManager.Instance.PlayMenuClip(1);
            AudioManager.Instance.PlayAnnouncerClip(1);
        }

        public void _OnArcadeButtonPressed()
        {
            Manager.matchSettings.SelectedMode = 0;
            Manager.matchSettings.TimeLimit = 99;
            Visible = false;
            Manager.inputMenu.GoTo();
            AudioManager.Instance.PlayMenuClip(1);
        }

        public void _OnVersusButtonPressed()
        {
            Manager.matchSettings.SelectedMode = 1;
            Manager.matchSettings.TimeLimit = 99;
            Visible = false;
            Manager.matchMenu.GoTo();
            AudioManager.Instance.PlayMenuClip(1);
            AudioManager.Instance.PlayAnnouncerClip(2);
        }

        public void _OnTrainingButtonPressed()
        {
            Manager.matchSettings.SelectedMode = 3;
            Manager.matchSettings.TimeLimit = -1;
            Visible = false;
            Manager.inputMenu.GoTo();
            AudioManager.Instance.PlayMenuClip(1);
            AudioManager.Instance.PlayAnnouncerClip(3);
        }

        public void _OnReplayButtonPressed()
        {
            Manager.matchSettings.SelectedMode = 4;
            Manager.matchSettings.P1SelectedDevice = -1;
            Manager.matchSettings.P2SelectedDevice = -1;
            Manager.matchSettings.TimeLimit = 99;
        }

        public void _OnQuitButtonPressed()
        {
            AudioManager.Instance.PlayMenuClip(2);
            AudioManager.Instance.PlayAnnouncerClip(4);
            GetTree().Quit();
        }
    }
}
