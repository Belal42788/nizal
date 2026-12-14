using Godot;
using System;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    public readonly record struct TouchButton(Rect2 Area, string Label, string[] Actions);

    public readonly record struct TouchSpace(float Dp, Rect2 Safe);

    /// <summary>
    /// Tap targets for menus. A tap only presses the input actions the keyboard presses,
    /// one after another, so the menu code reads them as usual.
    /// </summary>
    public partial class TouchButtons : Control
    {

        private const float Margin = 20; //dp
        private const int HoldTicks = 2; //A simulated press is seen on the following physics tick

        private readonly Func<TouchSpace, IEnumerable<TouchButton>> layout;
        private readonly Queue<string> queue = new();
        private string current;
        private int ticks;

        public TouchButtons(Func<TouchSpace, IEnumerable<TouchButton>> buttons)
        {
            layout = buttons;
        }

        public static float UnitsPerDp(CanvasItem item)
        {
            float unitsPerPixel = item.GetViewportRect().Size.Y / Mathf.Max(DisplayServer.WindowGetSize().Y, 1);

            return DisplayServer.ScreenGetDpi() / 160f * unitsPerPixel;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            //Run before the menus read the actions
            ProcessPhysicsPriority = -200;
        }

        public override void _ExitTree()
        {
            if (current != null) Input.ActionRelease(current);
            current = null;
            queue.Clear();

        }

        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventScreenTouch touch || !touch.Pressed) return;
            if (!IsVisibleInTree()) return;
            //Sequences are computed from the current selection, so wait for the last one to finish
            if (current != null || queue.Count > 0) return;

            Vector2 position = GetGlobalTransformWithCanvas().AffineInverse() * touch.Position;
            foreach (TouchButton button in layout(Space()))
            {
                if (!button.Area.HasPoint(position)) continue;
                foreach (string action in button.Actions) queue.Enqueue(action);
                return;
            }

        }

        public override void _PhysicsProcess(double delta)
        {
            if (current != null)
            {
                if (++ticks < HoldTicks) return;
                Input.ActionRelease(current);
                current = null;
            }
            else if (queue.Count > 0)
            {
                current = queue.Dequeue();
                ticks = 0;
                Input.ActionPress(current);
            }


            if (IsVisibleInTree()) QueueRedraw();
        }

        public override void _Draw()
        {
            TouchSpace space = Space();
            Font font = ThemeDB.FallbackFont;
            int fontSize = (int)(14 * space.Dp);

            foreach (TouchButton button in layout(space))
            {
                //A button without a label is an invisible tap zone over existing art
                if (button.Label == null) continue;
                DrawRect(button.Area, new Color(0, 0, 0, 0.45f));
                DrawRect(button.Area, new Color(1, 1, 1, 0.6f), false, space.Dp);

                Vector2 text = new Vector2(button.Area.Position.X, button.Area.GetCenter().Y + fontSize * 0.35f);
                DrawString(font, text, button.Label, HorizontalAlignment.Center, button.Area.Size.X, fontSize);
            }
        }

        private TouchSpace Space()
        {
            float dp = UnitsPerDp(this);
            Vector2 view = GetViewportRect().Size;
            float unitsPerPixel = view.Y / Mathf.Max(DisplayServer.WindowGetSize().Y, 1);

            //Same safe-area rule as the fight controls
            Rect2I safe = DisplayServer.GetDisplaySafeArea();
            Vector2I screen = DisplayServer.ScreenGetSize();
            float left = Mathf.Max(safe.Position.X, 0) * unitsPerPixel + Margin * dp;
            float top = Mathf.Max(safe.Position.Y, 0) * unitsPerPixel;

            float right = view.X - Mathf.Max(screen.X - safe.End.X, 0) * unitsPerPixel - Margin * dp;
            float bottom = view.Y - Mathf.Max(screen.Y - safe.End.Y, 0) * unitsPerPixel - Margin * dp;

            return new TouchSpace(dp, new Rect2(left, top, right - left, bottom - top));
        }
    }
}
