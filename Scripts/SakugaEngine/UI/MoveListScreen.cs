using Godot;

namespace SakugaEngine.UI
{
    //A prototype: one screen that says what the moves are and how to do them. Not reachable from
    //the menu yet - it exists so the layout can be looked at before it is wired in.
    public partial class MoveListScreen : Control
    {
        private static readonly string[][] Rows =
        {
            new[] { "STANDING", "LP", "RP", "LK" },
            new[] { "CROUCHING", "DOWN + LP", "DOWN + RP", "DOWN + LK" },
            new[] { "JUMPING", "AIR + LP", "AIR + RP", "AIR + LK" },
        };

        private static readonly string[][] Specials =
        {
            new[] { "FORWARD, FORWARD + RP", "dash strike" },
            new[] { "QCF + RP", "three-hit strike, 700 a hit" },
            new[] { "DP + LK", "rising strike" },
            new[] { "RP + LK", "throw" },
            new[] { "QCF + RP + LK", "super" },
        };

        private const float Margin = 26f;

        public override void _Ready()
        {
            MenuSkin.Backdrop(this);
            float scale = UiScale.Dp;
            float offsetX = UiScale.OffsetX;

            Label title = Make("Title", 0, 14, 800, 34, MenuSkin.Cream, true);
            title.Text = "MOVES";

            Label back = Make("Back", 604, 14, 170, 24, MenuSkin.Muted, false);
            back.Text = "BACK";
            back.HorizontalAlignment = HorizontalAlignment.Right;

            Label note = Make("Note", 0, 48, 800, 18, MenuSkin.Muted, false);
            note.Text = "LIGHT 400     MEDIUM 650     HEAVY 900";

            float y = 78;
            foreach (string[] row in Rows)
            {
                for (int c = 0; c < row.Length; c++)
                {
                    Label cell = Make("R" + y + "C" + c, 30 + c * 190, y, 180, 20, c == 0 ? MenuSkin.Muted : MenuSkin.Cream, false);
                    cell.Text = row[c];
                    if (c > 0) cell.HorizontalAlignment = HorizontalAlignment.Center;
                }
                y += 26;
            }

            y += 12;
            foreach (string[] special in Specials)
            {
                Label input = Make("I" + y, 30, y, 260, 20, MenuSkin.Cream, false);
                input.Text = special[0];
                Label what = Make("W" + y, 300, y, 380, 20, MenuSkin.Muted, false);
                what.Text = special[1];
                y += 26;
            }
        }

        private Label Make(string name, float x, float y, float w, float h, Color color, bool big)
        {
            float scale = UiScale.Dp;
            Label label = new Label { Name = name };
            AddChild(label);
            label.Position = new Vector2(UiScale.OffsetX + (x + Margin) * scale, y * scale);
            label.Size = new Vector2(w * scale, h * scale);
            label.VerticalAlignment = VerticalAlignment.Center;
            if (big) MenuSkin.TitleText(label, color);
            else MenuSkin.LabelText(label, color);
            return label;
        }
    }
}
