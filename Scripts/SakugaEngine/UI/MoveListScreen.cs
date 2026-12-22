using Godot;

namespace SakugaEngine.UI
{
    //MoveName is the resource name, not the command. The inputs here follow each move's
    //MotionInputs resource and the touchscreen's A/B/C/D labels.
    public partial class MoveListScreen : Control
    {
        private const float Margin = 26f;
        public event System.Action Closed;

        private static readonly string[][] Rows =
        {
            new[] { "Light punch", "LP" },
            new[] { "Strong punch", "RP" },
            new[] { "Kick", "LK" },
            new[] { "Low light", "DOWN + LP" },
            new[] { "Low strong", "DOWN + RP" },
            new[] { "Low kick", "DOWN + LK" },
            new[] { "Air light", "AIR + LP" },
            new[] { "Air strong", "AIR + RP" },
            new[] { "Air kick", "AIR + LK" },
            new[] { "Dash attack", "DASH, THEN RP" },
            new[] { "Special", "LP + RK" },
            new[] { "Forward special", "FWD + LP + RK" },
            new[] { "Air special", "DOWN + LP + RK" },
            new[] { "Charge kick", "FWD + LK" },
            new[] { "Throw", "FWD + RK" },
            new[] { "Super", "QCF + RP + LK" },
        };

        public override void _Ready()
        {
            MenuSkin.Backdrop(this);
            float scale = UiScale.Dp;

            Label title = Make("Title", 0, 14, 400, 34, MenuSkin.Cream, true);
            title.Text = "MOVES";

            Button back = new Button { Name = "Back", Text = "BACK" };
            MenuSkin.SkinButton(back, false);
            AddChild(back);
            back.Position = UiScale.Grid(665, 16);
            back.Size = new Vector2(109, 36) * scale;
            back.Pressed += Close;
            back.GrabFocus();

            Label ladder = Make("Ladder", 0, 50, 760, 18, MenuSkin.Muted, false);
            ladder.Text = "LIGHT 400     MEDIUM 650     HEAVY 900";

            float y = 84;
            for (int i = 0; i < Rows.Length; i++)
            {
                float x = i < 8 ? 0 : 380;
                float row = i < 8 ? y + i * 26 : y + (i - 8) * 26;
                Label name = Make("N" + i, x, row, 205, 20, MenuSkin.Cream, false);
                name.Text = Rows[i][0];
                Label input = Make("I" + i, x + 210, row, 170, 20, MenuSkin.Muted, false);
                input.Text = Rows[i][1];
            }

            Label super = Make("Super", 0, 300, 760, 20, MenuSkin.Cream, false);
            super.Text = "SUPER COSTS A FULL METER. 2,500 BASE DAMAGE.";
            Label note = Make("CommandKey", 0, 328, 760, 20, MenuSkin.Muted, false);
            note.Text = "QCF: DOWN, DOWN-FORWARD, FORWARD.  ON KEYBOARD, SPECIAL IS E.";
        }

        private void Close()
        {
            if (IsQueuedForDeletion()) return;
            QueueFree();
            Closed?.Invoke();
        }

        public override void _UnhandledInput(InputEvent input)
        {
            if (!input.IsActionPressed("ui_cancel")) return;
            GetViewport().SetInputAsHandled();
            Close();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationWMGoBackRequest) Close();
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
