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

        private const int HoldTicks = 2; //A simulated press is seen on the following physics tick

        //One set of plate constants for every menu screen. A plate measured in these grid units
        //lands on the art it belongs to at any aspect, and a label plate is wide enough for the
        //longest word the menus use (BACK, SONG -), so no plate is ever sized from its lettering.
        public const float ArrowCell = 40;  //square arrow plate
        public const float PlateW = 100;    //BACK, OK and the song keys, wide enough for "SONG -" at plate type
        public const float PlateH = 36;
        public const float Inset = 20;      //fixed inner margin of the grid
        public const float PlateTextMargin = 7;  //air between a plate's lettering and its edge
        public const float SongPlateW = 118;     //the song keys carry the longest labels on the band

        private readonly Func<TouchSpace, IEnumerable<TouchButton>> layout;
        private readonly Queue<string> queue = new();
        private string current;
        private int ticks;
        private ulong pressFrame;

        public TouchButtons(Func<TouchSpace, IEnumerable<TouchButton>> buttons)
        {
            layout = buttons;
        }

        //One unit of the 800x360 grid every menu in this game is drawn on. A plate measured in
        //grid units lands on the art it belongs to at any aspect and on any screen, and it is
        //the same size on a phone as in a capture. Reading the screen's dpi here instead was
        //what made the plates four times bigger on a phone than in a frame of the same build.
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
                //A tap has to outlive a rendered frame, not only two physics ticks. Below about
                //30 fps both the press and the release landed between two frames, so the screen
                //polled a button that was already up and the tap was dropped.
                if (Engine.GetProcessFrames() <= pressFrame) return;
                Input.ActionRelease(current);
                current = null;
            }
            else if (queue.Count > 0)
            {
                current = queue.Dequeue();
                ticks = 0;
                pressFrame = Engine.GetProcessFrames();
                Input.ActionPress(current);
            }


            if (IsVisibleInTree()) QueueRedraw();
        }

        //One plate for every menu tap target, so BACK, OK, the arrows and the song keys read
        //as the same control as the pills on the screens behind them.
        private static readonly Color PlateFill = new Color(0.106f, 0.098f, 0.078f, 0.92f);
        private static readonly Color PlateEdge = new Color(0.478f, 0.341f, 0.094f, 1f);
        private static readonly Color PlateText = new Color(0.937f, 0.898f, 0.796f, 1f);
        private static Font plateFont;

        public override void _Draw()
        {
            TouchSpace space = Space();
            plateFont ??= GD.Load<Font>("res://assets/fonts/PressStart2P-Regular.ttf") ?? ThemeDB.FallbackFont;
            Font font = plateFont;
            foreach (TouchButton button in layout(space))
            {
                //A button without a label is an invisible tap zone over existing art
                if (button.Label == null) continue;
                //The plate is the constant and the lettering comes from the game's type set, so a
                //plate label is the same size as every other plate label in the game.
                int fontSize = MenuSkin.Px(MenuSkin.PlateUnits);
                //A plate label has to sit inside its own plate with room either side. The plate
                //width is fixed in grid units, so a label wider than the plate used to run into
                //its neighbour: "SONG +" ended up touching the OK plate. Fit the lettering to the
                //plate, minus a margin, and the label can never reach the edge whatever it says.
                float margin = PlateTextMargin * space.Dp;
                float room = Mathf.Max(1f, button.Area.Size.X - margin * 2f);
                float measured = font.GetStringSize(button.Label, HorizontalAlignment.Left, -1, fontSize).X;
                if (measured > room && measured > 0f)
                    fontSize = Mathf.Max(6, Mathf.FloorToInt(fontSize * room / measured));
                DrawRect(button.Area, PlateFill);
                DrawRect(button.Area, PlateEdge, false, Mathf.Max(1f, space.Dp));

                Vector2 text = new Vector2(button.Area.Position.X, button.Area.GetCenter().Y + fontSize * 0.35f);
                DrawString(font, text, button.Label, HorizontalAlignment.Center, button.Area.Size.X, fontSize, PlateText);
            }
        }

        private TouchSpace Space()
        {
            float dp = UiScale.Dp;

            //The grid the screens are drawn on: 800x360, scaled to fit and centred across the
            //width, top-aligned like SelectScreen's own placement. The safe rect is that grid,
            //not a guess at the device's screen insets, so a plate sits where the art sits.
            float offsetX = UiScale.OffsetX;

            return new TouchSpace(dp, new Rect2(offsetX, 0, UiScale.GridWidth * dp, UiScale.GridHeight * dp));
        }
    }
}
