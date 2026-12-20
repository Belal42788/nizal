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

            //Replay mode sets a mode and starts nothing: the button did nothing a player could see,
            //and a dead button reads as a broken menu. It comes back when replays exist.
            Button replay = GetNodeOrNull<Button>("VBoxContainer/Button_Replay");
            if (replay != null) replay.Visible = false;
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
            //Both phones run the same clock and the same round count, whatever the menus were left
            //on before: the online path used to inherit them, so a phone that had just played
            //training met a phone that had played versus on a different clock.
            Manager.matchSettings.TimeLimit = 99;
            Manager.matchSettings.RoundsToWin = 2;
            Visible = false;
            Manager.inputMenu.GoTo();
            AudioManager.Instance.PlayMenuClip(1);
            AudioManager.Instance.PlayAnnouncerClip(1);
        }

        public void _OnMoveListButtonPressed()
        {
            PackedScene screen = GD.Load<PackedScene>("res://Scenes/MoveList.tscn");
            if (screen == null) return;
            MoveListScreen list = screen.Instantiate<MoveListScreen>();
            list.Closed += GoTo;
            GetTree().CurrentScene.AddChild(list);
            list.SetAnchorsPreset(LayoutPreset.FullRect);
            Visible = false;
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
