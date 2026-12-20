using Godot;
using SakugaEngine.Game;

namespace SakugaEngine.UI
{
	public partial class PauseMenu : Control
	{
		[Export] private Button firstButton;

		//The column and the title are moved out of this menu and onto the screen root when the menu
		//is laid out, so they are kept here by reference. Looking them up by path on the way out
		//found nothing once they had moved, which left the title and the four plates sitting over
		//the match for the rest of the round, and over the results screen after it.
		private VBoxContainer buttonColumn;
		private Label titleLabel;

		public void CallPauseMenu(bool paused)
        {
			Visible = paused;
			if (paused)
			{
				LayoutButtons();
				firstButton.GrabFocus();
				return;
			}

			if (buttonColumn != null && IsInstanceValid(buttonColumn)) buttonColumn.Visible = false;
			if (titleLabel != null && IsInstanceValid(titleLabel)) titleLabel.Visible = false;
		}

		//The screen the menu was laid out for can change under it, so a resize asks for the same
		//layout again rather than leaving the plates where the old screen put them.
		public void Relayout()
		{
			if (Visible) LayoutButtons();
		}

		//Four buttons, four plates, one column, sized from the screen rather than from this small
		//menu box. They used to sit in a row of 150-unit cells, so the longer labels ran into each
		//other and only the focused one was drawn as a plate.
		private void LayoutButtons()
		{
			Vector2 vp = GetViewportRect().Size;
			//After the first layout the column lives on the screen root, not under this menu,
			//so a path lookup finds nothing and a fresh empty column replaced the real one:
			//the second open showed no buttons. The cached reference is the column.
			VBoxContainer column = buttonColumn != null && IsInstanceValid(buttonColumn)
				? buttonColumn
				: GetNodeOrNull<VBoxContainer>("ButtonColumn");
			if (column == null)
			{
				HBoxContainer row = GetNodeOrNull<HBoxContainer>("HBoxContainer");
				column = new VBoxContainer { Name = "ButtonColumn" };
				AddChild(column);
				if (row != null)
				{
					foreach (Node node in row.GetChildren())
					{
						row.RemoveChild(node);
						column.AddChild(node);
					}
					row.QueueFree();
				}
			}

			//The column is centred on the screen, so it lives next to this menu rather than inside
			//its narrow box, and it is shown and hidden with the menu.
			Node screen = GetParent();
			if (screen != null && column.GetParent() != screen) column.Reparent(screen, false);
			buttonColumn = column;
			column.Visible = true;

			float pw = Mathf.Round(vp.X * 0.24f);
			float ph = Mathf.Round(vp.Y * 0.058f);
			float gap = Mathf.Round(vp.Y * 0.014f);
			int count = Mathf.Max(1, column.GetChildCount());
			float total = count * ph + (count - 1) * gap;
			float centreY = vp.Y * 0.5f + vp.Y * 0.03f;

			column.AddThemeConstantOverride("separation", Mathf.RoundToInt(gap));
			column.AnchorLeft = 0.5f;
			column.AnchorRight = 0.5f;
			column.AnchorTop = 0f;
			column.AnchorBottom = 0f;
			column.OffsetLeft = -pw / 2f;
			column.OffsetRight = pw / 2f;
			column.OffsetTop = centreY - total / 2f;
			column.OffsetBottom = centreY + total / 2f;

			//Same reparenting as the column: on the second open the title is no longer a
			//child of this menu, and it stayed hidden because the lookup came back empty.
			Label title = titleLabel != null && IsInstanceValid(titleLabel)
				? titleLabel
				: GetNodeOrNull<Label>("Label");
			if (title != null)
			{
				if (screen != null && title.GetParent() != screen) title.Reparent(screen, false);
				titleLabel = title;
				title.Visible = true;
				title.AnchorLeft = 0.5f;
				title.AnchorRight = 0.5f;
				title.AnchorTop = 0f;
				title.AnchorBottom = 0f;
				title.OffsetLeft = -vp.X * 0.2f;
				title.OffsetRight = vp.X * 0.2f;
				title.OffsetTop = column.OffsetTop - vp.Y * 0.075f;
				title.OffsetBottom = column.OffsetTop - vp.Y * 0.005f;
				title.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(vp.Y * 0.045f));
			}

			foreach (Node node in column.GetChildren())
			{
				if (node is not Button button) continue;
				button.CustomMinimumSize = new Vector2(pw, ph);
				MenuSkin.LabelText(button, MenuSkin.Cream);
				button.AddThemeStyleboxOverride("normal", PlateStyle(false));
				button.AddThemeStyleboxOverride("hover", PlateStyle(true));
				button.AddThemeStyleboxOverride("pressed", PlateStyle(true));
				button.AddThemeStyleboxOverride("focus", PlateStyle(true));
				button.AddThemeColorOverride("font_color", MenuSkin.Cream);
				button.AddThemeColorOverride("font_hover_color", new Color(0.10f, 0.07f, 0.03f));
				button.AddThemeColorOverride("font_pressed_color", new Color(0.10f, 0.07f, 0.03f));
				button.AddThemeColorOverride("font_focus_color", new Color(0.10f, 0.07f, 0.03f));
			}
		}

		private static StyleBoxFlat PlateStyle(bool lit)
		{
			StyleBoxFlat plate = new StyleBoxFlat();
			plate.BgColor = lit ? new Color(0.878f, 0.678f, 0.274f) : new Color(0.129f, 0.11f, 0.078f);
			plate.BorderColor = lit ? new Color(0.98f, 0.878f, 0.596f) : new Color(0.478f, 0.341f, 0.094f);
			plate.SetBorderWidthAll(1);
			plate.SetCornerRadiusAll(6);
			plate.ContentMarginLeft = 16;
			plate.ContentMarginRight = 16;
			return plate;
		}
		private void _on_button_resume_pressed()
		{
			if (!Visible) return;
			GameManager.Instance.PauseControl(false);
		}

		private void _on_button_restart_pressed()
		{
			if (!Visible) return;
			LoadingScreenManager.Instance.LoadScene("res://Scenes/TestScene.tscn");
			Visible = false;
		}

		private void _on_button_char_select_pressed()
		{
			if (!Visible) return;
			LoadingScreenManager.Instance.LoadScene("res://Scenes/SelectScreen.tscn");
			Visible = false;
		}

		private void _on_button_main_menu_pressed()
		{
			if (!Visible) return;
			LoadingScreenManager.Instance.LoadScene("res://Scenes/MainMenu.tscn");
			Visible = false;
		}
	}
}
