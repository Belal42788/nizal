using Godot;

namespace SakugaEngine.UI
{
	public partial class InputSelectMenu : Control
	{
        [Export] private MainMenuManager Manager;
        [Export] private Control DeviceWidgetKeyboard1;
        [Export] private Control DeviceWidgetKeyboard2;
        [Export] private Control DeviceWidgetController1;
        [Export] private Control DeviceWidgetController2;
        [Export] private Control PivotP1;
        [Export] private Control PivotP2;

        Vector2 k1Pos;
        Vector2 k2Pos;
        Vector2 j1Pos;
        Vector2 j2Pos;
        //Where a joined device's card goes. The old pivots put it straight over the left arrow -
        //and the right one half off the screen - so taking a device covered a control the player
        //still has to press. The slots are the empty band above the grid, mirrored for player 2.
        Vector2 slotP1;
        Vector2 slotP2;

		public override void _Ready()
		{
			k1Pos = DeviceWidgetKeyboard1.Position;
            k2Pos = DeviceWidgetKeyboard2.Position;
            j1Pos = DeviceWidgetController1.Position;
            j2Pos = DeviceWidgetController2.Position;

            Manager.matchSettings.P1SelectedDevice = -1;
            Manager.matchSettings.P2SelectedDevice = -1;

            Skin();
            LayoutCards();

            SetupTouch();
		}

		//One 2x2 grid sized from the real viewport, so the cards stop floating in the middle
		//of dead space at phone widths.
		private void LayoutCards()
		{
			float scale = UiScale.Dp;
			float offsetX = UiScale.OffsetX;
			float cardW = 200f * scale;
			float cardH = 96f * scale;
			float gap = 16f * scale;
			float startX = offsetX + 400f * scale - cardW - gap * 0.5f;
			float startY = 132f * scale;

			Control[] cards = { DeviceWidgetKeyboard1, DeviceWidgetKeyboard2, DeviceWidgetController1, DeviceWidgetController2 };
			for (int i = 0; i < cards.Length; i++)
			{
				Control card = cards[i];
				if (card == null) continue;
				Vector2 at = new Vector2(startX + (i % 2) * (cardW + gap), startY + (i / 2) * (cardH + gap));
				card.Position = at;
				card.Size = new Vector2(cardW, cardH);

				Control rect = card.GetNodeOrNull<Control>("ColorRect");
				if (rect != null) { rect.Position = Vector2.Zero; rect.Size = card.Size; }
				Control plate = card.GetNodeOrNull<Control>("ColorRectPlate");
				if (plate != null) { plate.Position = Vector2.Zero; plate.Size = card.Size; }
				Label label = card.GetNodeOrNull<Label>("Label");
				if (label != null)
				{
					label.Position = Vector2.Zero;
					label.Size = card.Size;
					label.HorizontalAlignment = HorizontalAlignment.Center;
					label.VerticalAlignment = VerticalAlignment.Center;
					label.AddThemeFontSizeOverride("font_size", MenuSkin.Px(MenuSkin.LabelUnits));
				}
			}

			//Nothing on this screen said how to join: left joins as player 1, right as player 2,
			//and the opposite arrow leaves. Two short lines in the gap between the title and the
			//grid, where a joined card cannot reach, so nothing has to be found by trial.
			MakeHint("JoinHintLine1", "LEFT joins as Player 1", 150f);
			MakeHint("JoinHintLine2", "RIGHT joins as Player 2", 172f);
			MakeHint("JoinHintLine3", "The opposite arrow leaves", 194f);

			k1Pos = cards[0].Position;
			k2Pos = cards[1].Position;
			j1Pos = cards[2].Position;
			j2Pos = cards[3].Position;

			//The band between the player tags and the first row of cards, mirrored left and right.
			//It is tall enough for a whole card, so nothing has to shrink to fit, and it clears the
			//arrows above and below by more than the plate margin.
			float slotY = 34f * scale;
			slotP1 = new Vector2(offsetX + 20f * scale, slotY);
			slotP2 = new Vector2(offsetX + 800f * scale - 20f * scale - cardW, slotY);
		}

		private void MakeHint(string name, string text, float y)
		{
			float scale = UiScale.Dp;
			float offsetX = UiScale.OffsetX;
			Label hint = GetNodeOrNull<Label>(name);
			if (hint == null)
			{
				hint = new Label { Name = name };
				AddChild(hint);
			}
			hint.Text = text;
			hint.HorizontalAlignment = HorizontalAlignment.Center;
			hint.VerticalAlignment = VerticalAlignment.Center;
			//Centred in the band between the two arrows, which is the only place on this screen a
			//joined card, the grid, the arrows or the corner plates cannot reach.
			hint.Position = new Vector2(offsetX + 200f * scale, y * scale);
			hint.Size = new Vector2(400f * scale, 24f * scale);
			MenuSkin.LabelText(hint, MenuSkin.Muted);
		}

		private void Skin()
		{
			MenuSkin.Backdrop(this);
			//The stock grey wedge behind the cards is replaced by the ink art.
			foreach (string name in new[] { "Background", "P1Back", "P2Back" })
			{
				Control old = GetNodeOrNull<Control>(name);
				if (old != null) old.Visible = false;
			}
			Control title = GetNodeOrNull<Control>("Label");
			if (title is Label heading) MenuSkin.TitleText(heading, MenuSkin.Cream);

			foreach (Control widget in new Control[] { DeviceWidgetKeyboard1, DeviceWidgetKeyboard2, DeviceWidgetController1, DeviceWidgetController2 })
			{
				if (widget == null) continue;
				Control rect = widget.GetNodeOrNull<Control>("ColorRect");
				if (rect != null) MenuSkin.PlateBehind(widget, rect, MenuSkin.Ink, MenuSkin.Gold);
				Label label = widget.GetNodeOrNull<Label>("Label");
				if (label != null) MenuSkin.LabelText(label, MenuSkin.Cream);
			}
		}

		public override void _Process(double delta)
        {
            base._Process(delta);
            
            InputSelectionScreen();
        }

        public void GoTo()
        {
            Visible = true;
        }

		private void InputSelectionScreen()
        {
            if (!Visible) return;

            if (Input.IsActionJustPressed("k1_left"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P2SelectedDevice == 0) Manager.matchSettings.P2SelectedDevice = -1;
                else if (Manager.matchSettings.P1SelectedDevice == -1) Manager.matchSettings.P1SelectedDevice = 0;
            }
            if (Input.IsActionJustPressed("k1_right"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P1SelectedDevice == 0) Manager.matchSettings.P1SelectedDevice = -1;
                else if (Manager.matchSettings.P2SelectedDevice == -1) Manager.matchSettings.P2SelectedDevice = 0;
            }
            
            if (Manager.matchSettings.P2SelectedDevice == 0) DeviceWidgetKeyboard1.Position = slotP2;
            else if (Manager.matchSettings.P1SelectedDevice == 0) DeviceWidgetKeyboard1.Position = slotP1;
            else DeviceWidgetKeyboard1.Position = k1Pos;

            if (Input.IsActionJustPressed("k2_left"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P2SelectedDevice == 1) Manager.matchSettings.P2SelectedDevice = -1;
                else if (Manager.matchSettings.P1SelectedDevice == -1) Manager.matchSettings.P1SelectedDevice = 1;
            }
            if (Input.IsActionJustPressed("k2_right"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P1SelectedDevice == 1) Manager.matchSettings.P1SelectedDevice = -1;
                else if (Manager.matchSettings.P2SelectedDevice == -1) Manager.matchSettings.P2SelectedDevice = 1;
            }
            
            if (Manager.matchSettings.P2SelectedDevice == 1) DeviceWidgetKeyboard2.Position = slotP2;
            else if (Manager.matchSettings.P1SelectedDevice == 1) DeviceWidgetKeyboard2.Position = slotP1;
            else DeviceWidgetKeyboard2.Position = k2Pos;

            if (Input.IsActionJustPressed("j1_left"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P2SelectedDevice == 2) Manager.matchSettings.P2SelectedDevice = -1;
                else if (Manager.matchSettings.P1SelectedDevice == -1) Manager.matchSettings.P1SelectedDevice = 2;
            }
            if (Input.IsActionJustPressed("j1_right"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P1SelectedDevice == 2) Manager.matchSettings.P1SelectedDevice = -1;
                else if (Manager.matchSettings.P2SelectedDevice == -1) Manager.matchSettings.P2SelectedDevice = 2;
            }
            
            if (Manager.matchSettings.P2SelectedDevice == 2) DeviceWidgetController1.Position = slotP2;
            else if (Manager.matchSettings.P1SelectedDevice == 2) DeviceWidgetController1.Position = slotP1;
            else DeviceWidgetController1.Position = j1Pos;

            if (Input.IsActionJustPressed("j2_left"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P2SelectedDevice == 3) Manager.matchSettings.P2SelectedDevice = -1;
                else if (Manager.matchSettings.P1SelectedDevice == -1) Manager.matchSettings.P1SelectedDevice = 3;
            }
            if (Input.IsActionJustPressed("j2_right"))
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P1SelectedDevice == 3) Manager.matchSettings.P1SelectedDevice = -1;
                else if (Manager.matchSettings.P2SelectedDevice == -1) Manager.matchSettings.P2SelectedDevice = 3;
            }
            
            if (Manager.matchSettings.P2SelectedDevice == 3) DeviceWidgetController2.Position = slotP2;
            else if (Manager.matchSettings.P1SelectedDevice == 3) DeviceWidgetController2.Position = slotP1;
            else DeviceWidgetController2.Position = j2Pos;

            bool key1Confirm = (Manager.matchSettings.P1SelectedDevice == 0 || Manager.matchSettings.P2SelectedDevice == 0) && Input.IsActionJustPressed("k1_accept");
            bool key2Confirm = (Manager.matchSettings.P1SelectedDevice == 1 || Manager.matchSettings.P2SelectedDevice == 1) && Input.IsActionJustPressed("k2_accept");
            bool joy1Confirm = (Manager.matchSettings.P1SelectedDevice == 2 || Manager.matchSettings.P2SelectedDevice == 2) && Input.IsActionJustPressed("j1_accept");
            bool joy2Confirm = (Manager.matchSettings.P1SelectedDevice == 3 || Manager.matchSettings.P2SelectedDevice == 3) && Input.IsActionJustPressed("j2_accept");

            if (Input.IsActionJustPressed("k1_return") || Input.IsActionJustPressed("k2_return") || Input.IsActionJustPressed("j1_return") || Input.IsActionJustPressed("j2_return"))
            {
                AudioManager.Instance.PlayMenuClip(2);
                Visible = false;
                //Versus picks its rules on the match settings screen first, so its
                //back button has to return there. Arcade and training open this
                //screen straight from the main menu, so they still go there.
                if (Manager.matchSettings.SelectedMode == 1) Manager.matchMenu.GoTo();
                else Manager.mainMenu.GoTo();
            }

            if (key1Confirm || key2Confirm || joy1Confirm || joy2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(3);
                if (Manager.matchSettings.SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE)
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/Lobby.tscn");
                else
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/SelectScreen.tscn");
            }
        }

        public void _onButton_P1_Pressed()
        {
            bool key2Confirm = Manager.matchSettings.P1SelectedDevice == 1;

            if (key2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(3);
                if (Manager.matchSettings.SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE)
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/Lobby.tscn");
                else
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/SelectScreen.tscn");
            }
            else
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P1SelectedDevice == -1)
                {
                    if (Manager.matchSettings.P2SelectedDevice == 1) Manager.matchSettings.P2SelectedDevice = -1;
                    Manager.matchSettings.P1SelectedDevice = 1;
                }
            }
        }

        public void _onButton_P2_Pressed()
        {
            bool key2Confirm = Manager.matchSettings.P2SelectedDevice == 1;

            if (key2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(3);
                if (Manager.matchSettings.SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE)
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/Lobby.tscn");
                else
                    LoadingScreenManager.Instance.LoadScene("res://Scenes/SelectScreen.tscn");
            }
            else
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (Manager.matchSettings.P2SelectedDevice == -1)
                {
                    if (Manager.matchSettings.P1SelectedDevice == 1) Manager.matchSettings.P1SelectedDevice = -1;
                    Manager.matchSettings.P2SelectedDevice = 1;
                }
            }
        }

        public void _onButton_Back_Pressed()
        {
            bool key2Confirm = Manager.matchSettings.P1SelectedDevice == 1 || Manager.matchSettings.P2SelectedDevice == 1;

            if (key2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(2);
                if (Manager.matchSettings.P1SelectedDevice == 1) Manager.matchSettings.P1SelectedDevice = -1;
                if (Manager.matchSettings.P2SelectedDevice == 1) Manager.matchSettings.P2SelectedDevice = -1;
            }
            else
            {
                AudioManager.Instance.PlayMenuClip(2);
                Visible = false;
                //Same rule as the return key: versus came through the match
                //settings screen, so its back button goes there, not to the menu.
                if (Manager.matchSettings.SelectedMode == 1) Manager.matchMenu.GoTo();
                else Manager.mainMenu.GoTo();
            }
        }
	}
}
