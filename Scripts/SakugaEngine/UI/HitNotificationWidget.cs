using Godot;
using SakugaEngine.Global;
using System;

namespace SakugaEngine.UI
{
	public partial class HitNotificationWidget : Control
	{
		[Export] private Label NotifLabel;

		//Air either side of the lettering, the same idea as the menu plates: the rule behind a
		//notification is drawn from its text, so no string can run off its own bar.
		private const float BarMargin = 6f;

		private ColorRect bar;

		public override void _Ready()
		{
			bar = GetNodeOrNull<ColorRect>("ColorRect");
		}

		public void View(HitNotificationPiece element)
		{
			Visible = element.Active;
			if (NotifLabel == null) return;
			NotifLabel.Text = element.NotifName;
			FitBar();
		}

		private void FitBar()
		{
			string text = NotifLabel.Text ?? "";
			Font font = NotifLabel.GetThemeFont("font");
			int fontSize = NotifLabel.GetThemeFontSize("font_size");
			if (text.Length == 0 || font == null || fontSize <= 0) return;

			float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
			if (width <= 0f) return;

			//The label was authored four times wider than its bar and the bar was fixed, so a
			//longer notification simply drew past it. Both are measured from the text now.
			NotifLabel.Size = new Vector2(width + 1f, NotifLabel.Size.Y);
			if (bar != null)
			{
				bar.Position = new Vector2(NotifLabel.Position.X - BarMargin, bar.Position.Y);
				bar.Size = new Vector2(width + BarMargin * 2f, bar.Size.Y);
			}
		}
	}
}
