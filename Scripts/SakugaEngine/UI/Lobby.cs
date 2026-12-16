using Godot;
using SakugaEngine.Game;
using SakugaEngine.Resources;

namespace SakugaEngine.UI
{
    //The online mode already exists in the engine (GameModes/GM_Online.tres) and routes here,
    //but there was no screen to say who this instance is or where the other player is, and
    //nothing ever called the rollback manager's CreatePlayerConnections. This screen is that
    //missing piece: it fills in the addresses and the device id, then goes on to the select
    //screen as usual.
    //It is built on the same 800x360 grid and the same plate and type set as Main Menu and
    //Match Settings, so it reads as part of the game instead of a raw engine dialog. Every
    //rect comes from that grid, so nothing sits against a screen edge at any aspect.
    public partial class Lobby : Control
    {
        private const string MatchSettingsPath = "res://MatchSettings.tres";
        private const string NextScene = "res://Scenes/SelectScreen.tscn";
        private const string BackScene = "res://Scenes/MainMenu.tscn";

        private LineEdit addressField;
        private LineEdit roomField;
        private Label statusLabel;

        private Label title;
        private Label hint;
        private Label addressCaption;
        private Label roomCaption;
        private Button hostButton;
        private Button joinButton;
        private Button backButton;

        public override void _Ready()
        {
            MatchSettings match = GD.Load<MatchSettings>(MatchSettingsPath);
            if (match != null) match.SpectatorCount = 0;

            MenuSkin.Backdrop(this);

            title = MakeLabel("LAN MATCH", MenuSkin.Cream);
            hint = MakeLabel("One player hosts, the other joins.\nBoth type the other player's address on the same network.", MenuSkin.Muted);
            addressCaption = MakeLabel("Other player's address", MenuSkin.Muted);
            roomCaption = MakeLabel("Room code (both players type the same)", MenuSkin.Muted);
            statusLabel = MakeLabel("", MenuSkin.Muted);

            addressField = MakeField("e.g. 192.168.1.20");
            roomField = MakeField("optional");

            hostButton = MakeButton("HOST", true);
            hostButton.Name = "HostButton";
            hostButton.Pressed += () => StartAs(0);

            joinButton = MakeButton("JOIN", true);
            joinButton.Name = "JoinButton";
            joinButton.Pressed += () => StartAs(1);

            backButton = MakeButton("BACK", false);
            backButton.Name = "BackButton";
            backButton.Pressed += GoBack;

            Layout();
            Resized += Layout;
        }

        //Every rect is in the 800x360 grid the other menus are drawn on, so the plates, the type
        //and the 20-unit inner margin are the ones the rest of the game uses. The old screen
        //anchored each widget on its own, which left the title and the hint against the left edge.
        private void Layout()
        {
            float dp = UiScale.Dp;
            float ox = UiScale.OffsetX;

            //Sizes come from the game's type set, by role, so this screen has no numbers of its own.
            Place(title, ox, dp, 40, 24, 720, 26, MenuSkin.TitleUnits);
            Place(hint, ox, dp, 100, 54, 600, 42, MenuSkin.LabelUnits);
            Place(addressCaption, ox, dp, 200, 110, 640, 16, MenuSkin.LabelUnits);
            Place(addressField, ox, dp, 220, 128, 360, 34, MenuSkin.LabelUnits);
            Place(roomCaption, ox, dp, 200, 174, 640, 16, MenuSkin.LabelUnits);
            Place(roomField, ox, dp, 300, 192, 200, 34, MenuSkin.LabelUnits);
            Place(hostButton, ox, dp, 210, 242, 170, TouchButtons.PlateH, MenuSkin.PlateUnits);
            Place(joinButton, ox, dp, 420, 242, 170, TouchButtons.PlateH, MenuSkin.PlateUnits);
            Place(backButton, ox, dp, TouchButtons.Inset, 304, TouchButtons.PlateW, TouchButtons.PlateH, MenuSkin.PlateUnits);
            Place(statusLabel, ox, dp, 40, 286, 720, 16, MenuSkin.LabelUnits);
        }

        private static void Place(Control c, float ox, float dp, float x, float y, float w, float h, float fontSizeUnits)
        {
            if (c == null) return;
            c.Position = new Vector2(ox + x * dp, y * dp);
            c.Size = new Vector2(w, h) * dp;
            c.AddThemeFontSizeOverride("font_size", MenuSkin.Px(fontSizeUnits));
        }

        private Label MakeLabel(string text, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.MouseFilter = MouseFilterEnum.Ignore;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            MenuSkin.LabelText(label, color);
            AddChild(label);
            return label;
        }

        private LineEdit MakeField(string placeholder)
        {
            LineEdit field = new LineEdit();
            field.PlaceholderText = placeholder;
            field.Alignment = HorizontalAlignment.Center;
            field.AddThemeStyleboxOverride("normal", MenuSkin.Plate(MenuSkin.InkDeep, MenuSkin.Gold));
            field.AddThemeStyleboxOverride("focus", MenuSkin.Plate(MenuSkin.InkDeep, MenuSkin.Brass));
            field.AddThemeColorOverride("font_color", MenuSkin.Cream);
            field.AddThemeColorOverride("font_placeholder_color", MenuSkin.Muted);
            field.AddThemeColorOverride("caret_color", MenuSkin.Brass);
            MenuSkin.LabelText(field, MenuSkin.Cream);
            AddChild(field);
            return field;
        }

        //HOST and JOIN are the two actions, so both are the primary plate; BACK is the quiet one.
        private Button MakeButton(string text, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.MouseFilter = MouseFilterEnum.Stop;
            MenuSkin.SkinButton(button, primary);
            AddChild(button);
            return button;
        }

        private void StartAs(int playerID)
        {
            MatchSettings match = GD.Load<MatchSettings>(MatchSettingsPath);
            if (match == null)
            {
                statusLabel.Text = "Match settings missing: " + MatchSettingsPath;
                return;
            }

            if (match.OnlineLocalDevice < 0)
            {
                statusLabel.Text = "Go back and select a local input device";
                return;
            }

            if (!NetplayConfig.Configure(playerID, addressField.Text, roomField.Text, out string error))
            {
                statusLabel.Text = error;
                return;
            }

            match.PlayerID = playerID;
            match.IsSpectator = false;

            statusLabel.Text = $"Player {playerID + 1} on port {NetplayConfig.Ports[playerID]}, " +
                $"looking for {NetplayConfig.Addresses[1 - playerID]}:{NetplayConfig.Ports[1 - playerID]}";
            LoadingScreenManager.Instance.LoadScene(NextScene);
        }

        public override void _Notification(int what)
        {
            base._Notification(what);
            if ((long)what == NotificationWMGoBackRequest) GoBack();
        }

        private void GoBack()
        {
            LoadingScreenManager.Instance.LoadScene(BackScene);
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event.IsActionPressed("ui_cancel")) GoBack();
        }
    }
}
