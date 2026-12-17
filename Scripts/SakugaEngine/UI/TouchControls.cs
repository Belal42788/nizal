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
        //A diagonal needs its smaller axis to be this much of the larger one, about 29 degrees
        //off an axis. Shallow angles read as the axis alone, which is what a thumb means.
        private const float DiagonalRatio = 0.55f;

        private const float ButtonSize = 52;
        private const float Gap = 10;
        private const float Margin = 20;

        //The super is a motion plus two of the attack buttons, so there is no button of its own:
        //four attack buttons only.
        private static readonly string[] Actions =
            { "up", "down", "left", "right", "face_a", "face_b", "face_c", "face_d" };
        private static readonly string[] Labels = { "LP", "RP", "LK", "RK" };
        private const int FirstButton = 4; //Index of face_a in Actions

        private readonly MatchSettings match;
        private readonly Dictionary<int, Vector2> fingers = new();
        private readonly HashSet<int> padFingers = new();
        private readonly bool[] latched = new bool[8]; //Keeps taps shorter than one tick
        private readonly bool[] pressed = new bool[8];
        private readonly Rect2[] buttons = new Rect2[4];

        private Vector2 padCenter;
        private Vector2 padRest;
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

            //The same 800x360 grid the menus use: one unit of the design, so the controls are
            //the same size on every phone and in every capture of this build.
            dp = UiScale.Dp;
            float offsetX = UiScale.OffsetX;

            float left = offsetX + Margin * dp;
            float right = offsetX + (UiScale.GridWidth - Margin) * dp;
            float bottom = UiScale.GridHeight * dp - Margin * dp;

            padRest = new Vector2(left + PadSize * dp / 2, bottom - PadSize * dp / 2);
            if (padFingers.Count == 0) padCenter = padRest;

            float size = ButtonSize * dp;
            float step = (ButtonSize + Gap) * dp;

            Vector2 topLeft = new Vector2(right - step - size, bottom - step - size);
            buttons[0] = new Rect2(topLeft, size, size);
            buttons[1] = new Rect2(topLeft + new Vector2(step, 0), size, size);
            buttons[2] = new Rect2(topLeft + new Vector2(0, step), size, size);
            buttons[3] = new Rect2(topLeft + new Vector2(step, step), size, size);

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
                    //The stick floats: a thumb landing anywhere in the left half of the screen
                    //puts the pad under it, so the player never has to find a fixed circle.
                    if (PadZone().HasPoint(position) && !OnAnyButton(position))
                    {
                        padFingers.Add(touch.Index);
                        padCenter = ClampPad(position);
                    }
                    Latch(touch.Index);
                }
                else
                {
                    fingers.Remove(touch.Index);
                    padFingers.Remove(touch.Index);
                    if (padFingers.Count == 0) padCenter = padRest;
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
            int device = match.GetTouchInputDevice();
            if (device < 0) return; //CPU against CPU

            string newPrefix = GlobalFunctions.GetPlayerPrefix(device);
            if (newPrefix != prefix)
            {

                ReleaseAll();
                prefix = newPrefix;
            }

            bool[] wanted = new bool[Actions.Length];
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
            int fontSize = (int)(19 * dp);
            //Dark fill reads over bright stages, bright fill when held, so the controls
            //stay legible against both the Cairo backdrop and dark menus.
            Color idle = new Color(0f, 0f, 0f, 0.72f);
            Color active = new Color(1f, 1f, 1f, 0.9f);
            Color ring = new Color(1f, 1f, 1f, 0.9f);

            bool[] held = new bool[Actions.Length];
            foreach (int finger in fingers.Keys) Read(finger, held);

            DrawCircle(padCenter, PadSize * dp / 2, idle);
            DrawArc(padCenter, PadSize * dp / 2, 0, Mathf.Tau, 48, ring, 2 * dp);
            Vector2[] directions = { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right };
            for (int i = 0; i < directions.Length; i++)
                DrawCircle(padCenter + directions[i] * 42 * dp, 12 * dp, held[i] ? active : idle);


            for (int i = 0; i < buttons.Length; i++)
            {
                Vector2 center = buttons[i].GetCenter();
                bool down = held[FirstButton + i];
                DrawCircle(center, buttons[i].Size.X / 2, down ? active : idle);
                DrawString(font, center + new Vector2(-buttons[i].Size.X / 2, fontSize * 0.35f), Labels[i],
                    HorizontalAlignment.Center, buttons[i].Size.X, fontSize,
                    down ? new Color(0f, 0f, 0f, 1f) : new Color(1f, 1f, 1f, 1f));
            }
        }

        private Vector2 ToLocalPosition(Vector2 viewportPosition) =>
            GetGlobalTransformWithCanvas().AffineInverse() * viewportPosition;

        //The lower left of the screen is the stick's territory: the buttons own the right, and
        //the top margin keeps the pad clear of the health cluster and the portraits.
        private const float PadZoneTopFraction = 0.45f;

        private Rect2 PadZone()
        {
            float width = UiScale.GridWidth * dp;
            float height = UiScale.GridHeight * dp;
            float top = height * PadZoneTopFraction;
            return new Rect2(new Vector2(0, top), new Vector2(width * 0.5f, height - top));
        }

        private bool OnAnyButton(Vector2 position)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].Grow(Gap * dp / 2).HasPoint(position)) return true;
            return false;
        }

        //Keep the whole pad on screen when a thumb lands near an edge.
        private Vector2 ClampPad(Vector2 position)
        {
            float half = PadSize * dp / 2;
            float width = UiScale.GridWidth * dp;
            float height = UiScale.GridHeight * dp;
            float top = height * PadZoneTopFraction + half;
            return new Vector2(
                Mathf.Clamp(position.X, half, width - half),
                Mathf.Clamp(position.Y, top, height - half));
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
                Vector2 offset = position - padCenter;
                float dead = PadDeadZone * dp;
                float ax = Mathf.Abs(offset.X);
                float ay = Mathf.Abs(offset.Y);
                bool horizontal = ax > dead;
                bool vertical = ay > dead;

                //Reading the two axes on their own meant a thumb about 20 degrees off horizontal
                //pressed a vertical direction as well, so walking jumped and holding back
                //crouched. A direction only pairs with the other axis on a real diagonal: the
                //smaller axis has to be at least DiagonalRatio of the larger one.
                if (horizontal && vertical)
                {
                    if (ay < ax * DiagonalRatio) vertical = false;
                    else if (ax < ay * DiagonalRatio) horizontal = false;
                }

                if (vertical && offset.Y < 0) state[0] = true;
                if (vertical && offset.Y > 0) state[1] = true;
                if (horizontal && offset.X < 0) state[2] = true;
                if (horizontal && offset.X > 0) state[3] = true;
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
