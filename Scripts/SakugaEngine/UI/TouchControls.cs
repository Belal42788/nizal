using Godot;
using System.Collections.Generic;
using SakugaEngine.Global;
using SakugaEngine.Resources;

namespace SakugaEngine.UI
{
    /// <summary>
    /// On-screen stick and four attack buttons. The stick is a real thumbstick: one base circle
    /// with a knob inside that follows the thumb anywhere in the circle and springs back to the
    /// centre when released. It still only presses the same input actions the keyboard uses, so
    /// GameManager.ReadInputs packs touch into the normal per-frame ushort.
    /// </summary>
    public partial class TouchControls : Control
    {
        //Sizes in dp
        private const float PadSize = 132;          //base diameter
        private const float KnobRadius = 27;        //knob radius
        //How far the knob's centre can leave the middle: its edge just reaches the base rim.
        private const float MaxTravel = PadSize / 2 - KnobRadius;
        //The knob moves freely inside this radius without asking the fighter to move.
        private const float DeadZone = 13;
        //A diagonal needs its smaller axis to be this much of the larger one, about 29 degrees
        //off an axis. Shallow angles read as the axis alone, which is what a thumb means.
        private const float DiagonalRatio = 0.55f;
        //How fast the knob springs back to the middle, per second.
        private const float ReturnSpeed = 26;

        //How far the thumb is from the middle, 1 to 15, for each device the stick drives. Zero
        //means "not the stick", which the input reader treats as full speed.
        private static readonly int[] Magnitudes = new int[4];

        private const float ButtonSize = 52;
        private const float Gap = 10;
        private const float Margin = 20;

        //The super is a motion plus two of the attack buttons, so there is no button of its own:
        //four attack buttons only. E, the special button, is the other diagonal pair, LP+RK
        //(A+D): B+C is already the super chord, and no move in the data uses A+D, so the chord
        //is free. It presses the real face_e action, so the input word, rollback and network
        //see exactly what a keyboard E would send.
        private static readonly string[] Actions =
            { "up", "down", "left", "right", "face_a", "face_b", "face_c", "face_d", "face_e" };
        private static readonly string[] Labels = { "LP", "RP", "LK", "RK" };
        private const int FirstButton = 4; //Index of face_a in Actions
        private const int FaceA = 4, FaceD = 7, FaceE = 8;
        //Two thumbs (or a thumb and a finger) never land on the same tick. The first of the
        //pair is held back this long waiting for the second; if it never comes, the press goes
        //out as itself, a few ticks late. Without the hold-back the first button's normal
        //would already be running when E arrived, and E commands match on E alone, so the
        //special could never come out.
        private const int ChordWindowTicks = 4;

        private readonly MatchSettings match;
        private readonly Dictionary<int, Vector2> fingers = new();
        private readonly HashSet<int> padFingers = new();
        //Touches that landed in the pad zone while another thumb already owns the stick.
        //They are ignored entirely: letting one re-centre the floating base teleported the
        //stick out from under the first thumb, and letting it slide onto the buttons
        //invented presses nobody aimed at.
        private readonly HashSet<int> ignoredFingers = new();
        private readonly bool[] latched = new bool[Actions.Length]; //Keeps taps shorter than one tick
        //Which finger latched which action, so a finger that slides off its button before
        //the tick can take its latch with it. Without this a fast slide from LP to RK
        //latched LP on the press and read RK held on the same tick: LP+RK, the E chord,
        //from a thumb that only ever meant one button.
        private readonly Dictionary<int, int> latchedByFinger = new();
        private readonly bool[] pressed = new bool[Actions.Length];
        //E-chord state: which of A/D is waiting for its partner (-1 none), how long it has
        //waited, and whether a chord is live or spent-but-still-held. A spent chord keeps both
        //buttons swallowed until both are released, so letting go of one half cannot fire the
        //other half's normal on the way out.
        private int chordPending = -1;
        private int chordWait;
        private int chordPassThrough = -1; //held-back button released as itself, still held
        private bool chordLive;
        private bool chordSpent;
        private readonly Rect2[] buttons = new Rect2[4];

        private Vector2 padCenter;
        private Vector2 padRest;
        private Vector2 knob; //knob offset from the centre, animated
        private float dp = 1;
        private string prefix = "";

        public TouchControls(MatchSettings matchSettings)
        {
            match = matchSettings;
        }

        public static int MagnitudeFor(int device) =>
            device >= 0 && device < Magnitudes.Length ? Magnitudes[device] : 0;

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

            //The grid is 800x360 (20:9) and top-aligned, so anchoring the controls to the
            //grid's bottom left them floating above the real bottom on a 16:9 screen, with
            //a dead band under the thumbs. Anchor to the viewport instead, and keep inside
            //the display safe area so a camera cutout or rounded corner cannot sit on a
            //button. On the phone the grid already fills the width, so nothing moves there
            //unless the safe area says so.
            Vector2 view = UiScale.View;
            Rect2 safe = SafeRect(view);
            float left = Mathf.Max(offsetX, safe.Position.X) + Margin * dp;
            float right = Mathf.Min(offsetX + UiScale.GridWidth * dp, safe.End.X) - Margin * dp;
            float bottom = Mathf.Min(view.Y, safe.End.Y) - Margin * dp;

            padRest = new Vector2(left + PadSize * dp / 2, bottom - PadSize * dp / 2);
            if (padFingers.Count == 0)
            {
                padCenter = padRest;
                knob = Vector2.Zero;
            }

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
            //Hidden means the pause or results screen owns the touches. Without this guard
            //the overlay kept latching fight actions under those screens and they landed
            //on resume.
            if (!Visible) return;

            if (@event is InputEventScreenTouch touch)
            {
                if (touch.Pressed)
                {
                    Vector2 position = ToLocalPosition(touch.Position);
                    fingers[touch.Index] = position;
                    //The stick floats: a thumb landing anywhere in the lower left puts the base
                    //under it, so the player never has to find a fixed circle. The base centres
                    //on the thumb and is allowed to hang over the screen edge; clamping it would
                    //mean a thumb near the edge starts already deflected.
                    if (PadZone().HasPoint(position) && !OnAnyButton(position))
                    {
                        if (padFingers.Count == 0)
                        {
                            padFingers.Add(touch.Index);
                            padCenter = position;
                            knob = Vector2.Zero;
                        }
                        else ignoredFingers.Add(touch.Index);
                    }
                    if (!ignoredFingers.Contains(touch.Index)) Latch(touch.Index);
                }
                else
                {
                    fingers.Remove(touch.Index);
                    padFingers.Remove(touch.Index);
                    ignoredFingers.Remove(touch.Index);
                    if (padFingers.Count == 0) padCenter = padRest;
                }
                QueueRedraw();
            }

            else if (@event is InputEventScreenDrag drag && fingers.ContainsKey(drag.Index))
            {
                fingers[drag.Index] = ToLocalPosition(drag.Position);
                //Sliding off the latched button before the tick cancels the latch: the
                //thumb changed its mind, or is on its way somewhere else.
                if (latchedByFinger.TryGetValue(drag.Index, out int latchedAction))
                {
                    bool[] now = new bool[Actions.Length];
                    Read(drag.Index, now);
                    if (!now[latchedAction])
                    {
                        latched[latchedAction] = false;
                        latchedByFinger.Remove(drag.Index);
                    }
                }
                //No latch on drag: the finger is still down, so the physics read sees where
                //it is. Latching every position a drag passed through combined buttons the
                //thumb merely slid across into chords (LP slid to RK read as the E chord),
                //and stick directions it crossed into diagonals it never settled on. The
                //latch exists for taps shorter than one tick, which arrive as presses.
                QueueRedraw();
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!Visible)
            {
                //Let go of anything held when the overlay was hidden, and stop reporting a
                //stick magnitude nobody is holding.
                if (fingers.Count > 0 || padFingers.Count > 0) ReleaseAll();
                int hiddenDevice = match.GetTouchInputDevice();
                if (hiddenDevice >= 0 && hiddenDevice < Magnitudes.Length)
                    Magnitudes[hiddenDevice] = 0;
                return;
            }

            AnimateKnob((float)delta);

            int device = match.GetTouchInputDevice();
            if (device < 0)
            {
                //Nobody is on touch: a magnitude left over from an earlier match would
                //slow a keyboard or CPU fighter that never touched the stick.
                System.Array.Clear(Magnitudes);
                return;
            }

            //Written before the input is read, so this tick's walk speed comes from this tick's thumb.
            if (device < Magnitudes.Length) Magnitudes[device] = StickMagnitude();

            string newPrefix = GlobalFunctions.GetPlayerPrefix(device);
            if (newPrefix != prefix)
            {
                ReleaseAll();
                prefix = newPrefix;
            }

            bool[] wanted = new bool[Actions.Length];
            latched.CopyTo(wanted, 0);
            System.Array.Clear(latched);
            latchedByFinger.Clear();
            foreach (int finger in fingers.Keys) Read(finger, wanted);
            ApplyEChord(wanted);

            for (int i = 0; i < Actions.Length; i++)
            {
                if (wanted[i] == pressed[i]) continue;
                if (wanted[i]) Input.ActionPress(prefix + "_" + Actions[i]);
                else Input.ActionRelease(prefix + "_" + Actions[i]);
                pressed[i] = wanted[i];
            }
        }

        //LP+RK together is E. Rewrites this tick's wanted set: the pair becomes face_e alone,
        //because command matching is exact — an E move does not match while A or D is also
        //down. A lone A or D is held back up to ChordWindowTicks for its partner, then goes
        //out as itself; a tap shorter than the window goes out on release so it is not lost.
        private void ApplyEChord(bool[] wanted)
        {
            bool a = wanted[FaceA], d = wanted[FaceD];
            wanted[FaceA] = wanted[FaceD] = wanted[FaceE] = false;

            if (chordLive)
            {
                if (a && d) { wanted[FaceE] = true; return; }
                chordLive = false;
                chordSpent = a || d; //one half still held: swallow it until both let go
                return;
            }
            if (chordSpent)
            {
                if (!a && !d) chordSpent = false;
                return;
            }

            if (chordPending >= 0)
            {
                int other = chordPending == FaceA ? FaceD : FaceA;
                bool pendingHeld = chordPending == FaceA ? a : d;
                bool otherHeld = chordPending == FaceA ? d : a;
                if (pendingHeld && otherHeld && other != chordPassThrough)
                {
                    chordPending = -1;
                    chordLive = true;
                    wanted[FaceE] = true;
                    return;
                }
                if (!pendingHeld)
                {
                    //Tapped and released inside the window: send the tap now, one tick.
                    wanted[chordPending] = true;
                    chordPending = -1;
                    if (otherHeld) { chordPending = other; chordWait = 0; }
                    return;
                }
                if (++chordWait >= ChordWindowTicks)
                {
                    wanted[chordPending] = true; //no partner came: it was a normal after all
                    chordPassThrough = chordPending;
                    chordPending = -1;
                    return;
                }
                else return; //still waiting, nothing goes out yet
            }

            if (chordPassThrough >= 0)
            {
                bool held = chordPassThrough == FaceA ? a : d;
                if (held)
                {
                    //Already sent as itself; a partner arriving now is too late to chord
                    //with it, so both simply read as held, as on a keyboard.
                    wanted[FaceA] = a;
                    wanted[FaceD] = d;
                    return;
                }
                chordPassThrough = -1;
            }

            if (a && d)
            {
                chordLive = true;
                wanted[FaceE] = true;
            }
            else if (a && !pressed[FaceA]) { chordPending = FaceA; chordWait = 0; }
            else if (d && !pressed[FaceD]) { chordPending = FaceD; chordWait = 0; }
            else
            {
                //Already-sent button still held (or re-pressed while its action is down):
                //pass it through untouched.
                wanted[FaceA] = a;
                wanted[FaceD] = d;
            }
        }

        //The knob follows the thumb exactly while held and springs back to the middle on release.
        private void AnimateKnob(float delta)
        {
            Vector2 target = Vector2.Zero;
            if (padFingers.Count > 0) target = PadOffset();

            if (knob.DistanceSquaredTo(target) < 0.01f)
            {
                knob = target;
                return;
            }

            knob = knob.Lerp(target, 1f - Mathf.Exp(-ReturnSpeed * delta));
            QueueRedraw();
        }

        public override void _Draw()
        {
            Font font = ThemeDB.FallbackFont;
            int fontSize = (int)(19 * dp);
            //Dark fill reads over bright stages, bright fill when held, so the controls
            //stay legible against both the Cairo backdrop and dark menus.
            Color idle = new Color(0f, 0f, 0f, 0.55f);
            Color active = new Color(1f, 1f, 1f, 0.92f);
            Color ring = new Color(1f, 1f, 1f, 0.75f);

            bool[] held = new bool[Actions.Length];
            foreach (int finger in fingers.Keys) Read(finger, held);

            //Base: a dark well with a bright rim and a faint gate ring at full travel.
            float baseRadius = PadSize * dp / 2;
            //A well, not a black disc: a soft dark centre under a brighter rim, so the stage
            //still reads through it and the stick sits on the screen instead of punching a
            //hole in it.
            DrawCircle(padCenter, baseRadius, new Color(0f, 0f, 0f, 0.30f));
            DrawCircle(padCenter, baseRadius * 0.94f, idle);
            DrawArc(padCenter, baseRadius, 0, Mathf.Tau, 64, ring, 2.5f * dp);
            DrawArc(padCenter, MaxTravel * dp, 0, Mathf.Tau, 64, new Color(1f, 1f, 1f, 0.14f), 1.5f * dp);

            //Knob: one disc that sits wherever the thumb has pushed it.
            Vector2 knobCenter = padCenter + knob * dp;
            bool stickHeld = padFingers.Count > 0;
            Color knobFill = stickHeld ? active : new Color(0.92f, 0.92f, 0.95f, 0.75f);
            DrawCircle(knobCenter, KnobRadius * dp, new Color(0f, 0f, 0f, 0.35f));
            DrawCircle(knobCenter, KnobRadius * dp - 1.5f * dp, knobFill);
            DrawArc(knobCenter, KnobRadius * dp, 0, Mathf.Tau, 48, new Color(0f, 0f, 0f, 0.45f), 2 * dp);
            //A small highlight keeps the knob reading as a raised cap rather than a flat disc.
            DrawCircle(knobCenter - new Vector2(0.28f, 0.32f) * KnobRadius * dp, KnobRadius * dp * 0.32f,
                new Color(1f, 1f, 1f, stickHeld ? 0.35f : 0.22f));

            for (int i = 0; i < buttons.Length; i++)
            {
                Vector2 center = buttons[i].GetCenter();
                bool down = held[FirstButton + i] ||
                    (held[FaceA] && held[FaceD] && (FirstButton + i == FaceA || FirstButton + i == FaceD));
                DrawCircle(center, buttons[i].Size.X / 2, down ? active : idle);
                DrawString(font, center + new Vector2(-buttons[i].Size.X / 2, fontSize * 0.35f), Labels[i],
                    HorizontalAlignment.Center, buttons[i].Size.X, fontSize,
                    down ? new Color(0f, 0f, 0f, 1f) : new Color(1f, 1f, 1f, 1f));
            }
        }

        private Vector2 ToLocalPosition(Vector2 viewportPosition) =>
            GetGlobalTransformWithCanvas().AffineInverse() * viewportPosition;

        //Display safe area converted from window pixels into canvas coordinates. Desktop
        //and harness windows report the full window, so this is the viewport there.
        private Rect2 SafeRect(Vector2 view)
        {
            Rect2I area = DisplayServer.GetDisplaySafeArea();
            Vector2I window = DisplayServer.WindowGetSize();
            if (area.Size.X <= 0 || area.Size.Y <= 0 || window.X <= 0 || window.Y <= 0)
                return new Rect2(Vector2.Zero, view);
            Vector2 scale = new Vector2(view.X / window.X, view.Y / window.Y);
            return new Rect2(new Vector2(area.Position.X, area.Position.Y) * scale,
                new Vector2(area.Size.X, area.Size.Y) * scale);
        }

        //The lower left of the screen is the stick's territory: the buttons own the right, and
        //the top margin keeps the pad clear of the health cluster and the portraits.
        private const float PadZoneTopFraction = 0.45f;

        private Rect2 PadZone()
        {
            float width = UiScale.View.X;
            float height = UiScale.View.Y;
            float top = height * PadZoneTopFraction;
            return new Rect2(new Vector2(0, top), new Vector2(width * 0.5f, height - top));
        }

        private bool OnAnyButton(Vector2 position)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].Grow(Gap * dp / 2).HasPoint(position)) return true;
            return false;
        }

        //How far the thumb is from the middle, as 1 to 15, or 0 when the stick is not held. The
        //dead zone already stops a direction being pressed, so anything above it walks.
        private int StickMagnitude()
        {
            if (padFingers.Count == 0) return 0;
            float travel = MaxTravel * dp;
            if (travel <= 0f) return 0;
            //Remap past the dead zone: direction only starts beyond it, so measuring from
            //the centre made the slowest possible walk a third of full speed and threw
            //away the fine end of the stick. Just past the dead zone is now the slowest
            //step and full travel is still full speed.
            float dead = DeadZone * dp;
            float ratio = (PadOffset().Length() - dead) / Mathf.Max(1f, travel - dead);
            return Mathf.Clamp(Mathf.RoundToInt(ratio * 15f), 1, 15);
        }

        //Offset of the held thumb from the base centre, kept inside the travel radius so the
        //knob never leaves the well.
        private Vector2 PadOffset()
        {
            foreach (int finger in padFingers)
            {
                Vector2 offset = fingers[finger] - padCenter;
                float max = MaxTravel * dp;
                if (offset.Length() > max) offset = offset.Normalized() * max;
                return offset;
            }
            return Vector2.Zero;
        }

        private void Latch(int finger)
        {
            bool[] state = new bool[Actions.Length];
            Read(finger, state);
            for (int i = 0; i < Actions.Length; i++)
            {
                if (!state[i]) continue;
                latched[i] = true;
                latchedByFinger[finger] = i;
            }
        }

        private void Read(int finger, bool[] state)
        {
            if (ignoredFingers.Contains(finger)) return;
            Vector2 position = fingers[finger];

            if (padFingers.Contains(finger))
            {
                Vector2 offset = position - padCenter;
                float dead = DeadZone * dp;
                //One radial dead zone: the stick says nothing until the thumb has left the
                //middle, whichever way it went.
                if (offset.Length() < dead) return;

                float ax = Mathf.Abs(offset.X);
                float ay = Mathf.Abs(offset.Y);
                bool horizontal = ax > 0;
                bool vertical = ay > 0;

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

        //Pausing or leaving the match has to let go of everything the overlay is holding, or the
        //presses it latched arrive when the match resumes.
        public void ReleaseInputs() => ReleaseAll();

        private void ReleaseAll()
        {
            fingers.Clear();
            padFingers.Clear();
            ignoredFingers.Clear();
            System.Array.Clear(latched);
            latchedByFinger.Clear();
            //The magnitude is static and outlives this overlay; leaving it set slowed the
            //next match's walk until the stick was touched again.
            System.Array.Clear(Magnitudes);
            chordPending = -1;
            chordPassThrough = -1;
            chordLive = chordSpent = false;
            for (int i = 0; i < Actions.Length; i++)
            {
                if (pressed[i]) Input.ActionRelease(prefix + "_" + Actions[i]);
                pressed[i] = false;
            }
            QueueRedraw();
        }
    }
}
