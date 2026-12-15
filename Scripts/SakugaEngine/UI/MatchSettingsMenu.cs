using Godot;
using SakugaEngine.Global;

namespace SakugaEngine.UI
{
	public partial class MatchSettingsMenu : Control
	{
		[Export] private MainMenuManager Manager;
		[Export] private Button firstButton;
		[Export] private OptionButton TimeLimitOp;
		[Export] private OptionButton RoundsOp;
		[Export] private OptionButton BotDiffOp;
		[Export] private OptionButton PauseModeOp;

		public override void _Ready()
		{
			MenuSkin.Backdrop(this);
			Control panel = GetNodeOrNull<Control>("Control");
			if (panel == null) return;
			Control rect = panel.GetNodeOrNull<Control>("ColorRect");
			if (rect != null) MenuSkin.PlateBehind(panel, rect, MenuSkin.Ink, MenuSkin.Gold);

			Label title = panel.GetNodeOrNull<Label>("Title");
			if (title != null) MenuSkin.TitleText(title, MenuSkin.Cream);

			//The label column was cut for the old font, so a long label ran into its own field.
			//Every label now ends on the same line, a fixed gap short of the field column, so no
			//row can collide however long the label is.
			foreach (string name in new[] { "Label_TimeLimit", "Label_Rounds", "Label_BotDiff", "Label_PauseMode" })
			{
				Label field = panel.GetNodeOrNull<Label>(name);
				if (field == null) continue;
				MenuSkin.LabelText(field, MenuSkin.Muted);
				field.OffsetLeft = -320;
				field.OffsetRight = -40;
				field.HorizontalAlignment = HorizontalAlignment.Right;
			}

			foreach (OptionButton option in new[] { TimeLimitOp, RoundsOp, BotDiffOp, PauseModeOp })
				if (option != null) MenuSkin.SkinOption(option);

			Button go = panel.GetNodeOrNull<Button>("Button_Go");
			if (go != null) MenuSkin.SkinButton(go, true);
			Button back = panel.GetNodeOrNull<Button>("Button_Back");
			if (back != null) MenuSkin.SkinButton(back, false);

			LayoutRows(panel);
		}

		//Two fixed columns: the labels right-aligned against the field column, the fields a fixed
		//width that grows rightwards. Without this a longer string at the new type size pushed a
		//field back over its own label.
		private void LayoutRows(Control panel)
		{
			const float FieldLeft = 50f;
			const float FieldWidth = 260f;
			const float LabelRight = 38f;
			const float LabelWidth = 360f;

			OptionButton[] fields = { TimeLimitOp, RoundsOp, BotDiffOp, PauseModeOp };
			string[] labels = { "Label_TimeLimit", "Label_Rounds", "Label_BotDiff", "Label_PauseMode" };

			for (int i = 0; i < fields.Length; i++)
			{
				OptionButton field = fields[i];
				if (field == null) continue;
				field.GrowHorizontal = Control.GrowDirection.End;
				field.OffsetLeft = FieldLeft;
				field.OffsetRight = FieldLeft + FieldWidth;

				Label label = panel.GetNodeOrNull<Label>(labels[i]);
				if (label == null) continue;
				label.GrowHorizontal = Control.GrowDirection.Begin;
				label.OffsetLeft = LabelRight - LabelWidth;
				label.OffsetRight = LabelRight;
				label.HorizontalAlignment = HorizontalAlignment.Right;
			}
		}

		public void GoTo()
        {
            Visible = true;
            firstButton.GrabFocus();
        }

		public void _OnGoButtonPressed()
		{
			Visible = false;
			int finalRoundTime = -1;
            switch (TimeLimitOp.Selected)
            {
                case 0:
                    finalRoundTime = 99;
                    break;
                case 1:
                    finalRoundTime = 90;
                    break;
                case 2:
                    finalRoundTime = 60;
                    break;
                case 3:
                    finalRoundTime = 30;
                    break;
                case 4:
                    finalRoundTime = 10;
                    break;
                case 5:
                    break;
            }
			Manager.matchSettings.TimeLimit = finalRoundTime;
			Manager.matchSettings.RoundsToWin = RoundsOp.Selected + 1;
			Manager.matchSettings.Difficulty = (BotDifficulty)BotDiffOp.GetSelectedId();
			Manager.inputMenu.GoTo();
		}

		public void _OnBackButtonPressed()
		{
			// Return to main menu
			Visible = false;
			Manager.mainMenu.GoTo();
		}
	}
}
