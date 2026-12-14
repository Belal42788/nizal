using Godot;
using System.Collections.Generic;
using SakugaEngine.Global;
using SakugaEngine.Resources;

namespace SakugaEngine.UI
{
    /// <summary>
    /// On-screen d-pad and five buttons. It only presses the same input actions the keyboard uses,
    /// so GameManager.ReadInputs packs touch into the normal per-frame ushort.
    /// </summary>
    public partial class TouchControls : Control
    {
        //Sizes in dp
        private const float PadSize = 132;
        private const float PadDeadZone = 18; //Leaves 48 dp for each direction

        private const float ButtonSize = 52;
        private const float SpecialSize = 48;
        private const float Gap = 10;
        private const float Margin = 20;

        private static readonly string[] Actions =
            { "up", "down", "left", "right", "face_a", "face_b", "face_c", "face_d", "face_e" };
        private static readonly string[] Labels = { "LP", "RP", "LK", "RK", "SP" };
        private const int FirstButton = 4; //Index of face_a in Actions

        private readonly MatchSettings match;
        private readonly Dictionary<int, Vector2> fingers = new();
        private readonly HashSet<int> padFingers = new();
        private readonly bool[] latched = new bool[9]; //Keeps taps shorter than one tick
        private readonly bool[] pressed = new bool[9];
        private readonly Rect2[] buttons = new Rect2[5];

        private Vector2 padCenter;
        private float dp = 1;
        private string prefix = "";

        public TouchControls(MatchSettings matchSettings)
        {
            match = matchSettings;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            //Run before the rollback manager reads the actions
            ProcessPhysicsPriority = -100;
            GetViewport().SizeChanged += Layout;

            Layout();
        }

        public override void _ExitTree()
        {
            GetViewport().SizeChanged -= Layout;
            ReleaseAll();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut) ReleaseAll();
        }

        private void Layout()
        {

            Vector2 view = GetViewportRect().Size;
            Vector2I window = DisplayServer.WindowGetSize();
            float unitsPerPixel = view.Y / Mathf.Max(window.Y, 1);
            dp = DisplayServer.ScreenGetDpi() / 160f * unitsPerPixel;

            //Keep clear of notches and rounded corners
            Rect2I safe = DisplayServer.GetDisplaySafeArea();
            Vector2I screen = DisplayServer.ScreenGetSize();
            float left = Mathf.Max(safe.Position.X, 0) * unitsPerPixel + Margin * dp;
            float right = view.X - Mathf.Max(screen.X - safe.End.X, 0) * unitsPerPixel - Margin * dp;
            float bottom = view.Y - Mathf.Max(screen.Y - safe.End.Y, 0) * unitsPerPixel - Margin * dp;

            padCenter = new Vector2(left + PadSize * dp / 2, bottom - PadSize * dp / 2);

            float size = ButtonSize * dp;
            float step = (ButtonSize + Gap) * dp;

            Vector2 topLeft = new Vector2(right - step - size, bottom - step - size);
            buttons[0] = new Rect2(topLeft, size, size);
            buttons[1] = new Rect2(topLeft + new Vector2(step, 0), size, size);
            buttons[2] = new Rect2(topLeft + new Vector2(0, step), size, size);
            buttons[3] = new Rect2(topLeft + new Vector2(step, step), size, size);

            float special = SpecialSize * dp;
            Vector2 specialPosition = new Vector2(topLeft.X - Gap * dp - special, topLeft.Y + size + Gap * dp / 2 - special / 2);
            buttons[4] = new Rect2(specialPosition, special, special);

            QueueRedraw();
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventScreenTouch touch)

            {
                if (touch.Pressed)
                {
                    Vector2 position = ToLocalPosition(touch.Position);
                    fingers[touch.Index] = position;
                    //A finger that starts on the pad stays on the pad until it lifts
                    if (PadArea().HasPoint(position)) padFingers.Add(touch.Index);
                    Latch(touch.Index);
                }
                else
                {
                    fingers.Remove(touch.Index);
                    padFingers.Remove(touch.Index);
                }
                QueueRedraw();
            }

            else if (@event is InputEventScreenDrag drag && fingers.ContainsKey(drag.Index))
            {
                fingers[drag.Index] = ToLocalPosition(drag.Position);
                Latch(drag.Index);
                QueueRedraw();
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            int device = match.P1SelectedDevice >= 0 ? match.P1SelectedDevice : match.P2SelectedDevice;
            if (device < 0) return; //CPU against CPU

            string newPrefix = GlobalFunctions.GetPlayerPrefix(device);
            if (newPrefix != prefix)
            {

                ReleaseAll();
                prefix = newPrefix;
            }

            bool[] wanted = new bool[9];
            latched.CopyTo(wanted, 0);
            System.Array.Clear(latched);
            foreach (int finger in fingers.Keys) Read(finger, wanted);

            for (int i = 0; i < Actions.Length; i++)
            {
                if (wanted[i] == pressed[i]) continue;
                if (wanted[i]) Input.ActionPress(prefix + "_" + Actions[i]);
                else Input.ActionRelease(prefix + "_" + Actions[i]);
                pressed[i] = wanted[i];
            }

        }

        public override void _Draw()
        {
            Font font = ThemeDB.FallbackFont;
            int fontSize = (int)(16 * dp);
            Color idle = new Color(1, 1, 1, 0.22f);
            Color active = new Color(1, 1, 1, 0.5f);

            bool[] held = new bool[9];
            foreach (int finger in fingers.Keys) Read(finger, held);

            DrawCircle(padCenter, PadSize * dp / 2, idle);
            Vector2[] directions = { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right };
            for (int i = 0; i < directions.Length; i++)
                DrawCircle(padCenter + directions[i] * 42 * dp, 12 * dp, held[i] ? active : idle);


            for (int i = 0; i < buttons.Length; i++)
            {
                Vector2 center = buttons[i].GetCenter();
                DrawCircle(center, buttons[i].Size.X / 2, held[FirstButton + i] ? active : idle);
                DrawString(font, center + new Vector2(-buttons[i].Size.X / 2, fontSize * 0.35f), Labels[i],
                    HorizontalAlignment.Center, buttons[i].Size.X, fontSize);
            }
        }

        private Vector2 ToLocalPosition(Vector2 viewportPosition) =>
            GetGlobalTransformWithCanvas().AffineInverse() * viewportPosition;

        private Rect2 PadArea()
        {
            //Slightly larger than the drawn pad so a thumb does not miss it

            float half = (PadSize / 2 + Margin) * dp;
            return new Rect2(padCenter - new Vector2(half, half), half * 2, half * 2);
        }

        private void Latch(int finger)
        {
            Read(finger, latched);
        }

        private void Read(int finger, bool[] state)
        {
            Vector2 position = fingers[finger];

            if (padFingers.Contains(finger))
            {
                //The two axes are read separately, so a corner gives a diagonal

                Vector2 offset = position - padCenter;
                float dead = PadDeadZone * dp;
                if (offset.Y < -dead) state[0] = true;
                if (offset.Y > dead) state[1] = true;
                if (offset.X < -dead) state[2] = true;
                if (offset.X > dead) state[3] = true;
                return;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                if (!buttons[i].Grow(Gap * dp / 2).HasPoint(position)) continue;
                state[FirstButton + i] = true;
                return;
            }
        }


        private void ReleaseAll()
        {
            fingers.Clear();
            padFingers.Clear();
            System.Array.Clear(latched);
            for (int i = 0; i < Actions.Length; i++)
            {
                if (pressed[i]) Input.ActionRelease(prefix + "_" + Actions[i]);
                pressed[i] = false;
            }
            QueueRedraw();
        }
    }
}
