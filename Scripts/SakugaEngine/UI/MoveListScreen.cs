using Godot;

namespace SakugaEngine.UI
{
    //One screen that says what the moves are and how to do them. The names in the left column are
    //the MoveName values from the move data, not descriptions of the animation; the right column is
    //the input a player actually presses. Not reachable from the menu yet - it exists so the layout
    //can be looked at before it is wired in.
    public partial class MoveListScreen : Control
    {
        private const float Margin = 26f;

        private static readonly string[][] Rows =
        {
            new[] { "5A", "LP" },
            new[] { "5B", "RP" },
            new[] { "5C", "LK" },
            new[] { "2A", "DOWN + LP" },
            new[] { "2B", "DOWN + RP" },
            new[] { "2C", "DOWN + LK" },
            new[] { "j.5A", "AIR + LP" },
            new[] { "j.5B", "AIR + RP" },
            new[] { "j.5C", "AIR + LK" },
            new[] { "66B", "FORWARD, FORWARD + RP" },
            new[] { "236A", "QUARTER CIRCLE FWD + LP" },
            new[] { "236B_1", "QUARTER CIRCLE FWD + RP" },
            new[] { "623C", "DRAGON PUNCH + LK" },
            new[] { "BC_Charge", "RP + LK" },
            new[] { "Throw", "LP + RP" },
            new[] { "236BC", "QUARTER CIRCLE FWD + RP + LK" },
        };

        public override void _Ready()
        {
            MenuSkin.Backdrop(this);
            float scale = UiScale.Dp;

            Label title = Make("Title", 0, 14, 400, 34, MenuSkin.Cream, true);
            title.Text = "MOVES";

            Label back = Make("Back", 604, 14, 170, 24, MenuSkin.Muted, false);
            back.Text = "BACK";
            back.HorizontalAlignment = HorizontalAlignment.Right;

            Label ladder = Make("Ladder", 0, 50, 760, 18, MenuSkin.Muted, false);
            ladder.Text = "LIGHT 400     MEDIUM 650     HEAVY 900";

            float y = 84;
            for (int i = 0; i < Rows.Length; i++)
            {
                float x = i < 8 ? 0 : 380;
                float row = i < 8 ? y + i * 26 : y + (i - 8) * 26;
                Label name = Make("N" + i, x, row, 110, 20, MenuSkin.Cream, false);
                name.Text = Rows[i][0];
                Label input = Make("I" + i, x + 112, row, 268, 20, MenuSkin.Muted, false);
                input.Text = Rows[i][1];
            }

            Label super = Make("Super", 0, 300, 760, 20, MenuSkin.Cream, false);
            super.Text = "236BC IS THE SUPER: IT NEEDS A FULL METER, 10,000 GAUGE. 7,500 DAMAGE FILLS ONE.";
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
