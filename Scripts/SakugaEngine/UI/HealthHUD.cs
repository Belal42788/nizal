using System;
using Godot;
using SakugaEngine.Global;

namespace SakugaEngine.UI
{
    public partial class HealthHUD : Control
    {    
        [ExportCategory("Player 1")]
        [Export] private TextureRect P1Portrait;
        [Export] private TextureProgressBar P1Health;
        [Export] private TextureProgressBar P1LostHealth;
        [Export] private TextureProgressBar P1RecoveryHealth;
        [Export] private TextureProgressBar P1Burst;
        [Export] private RoundsCounter P1Rounds;
        [Export] private ComboCounter P1Combo;
        [Export] private Label P1Name;
        [Export] private HitNotificationController P1Notif;
        
        [ExportCategory("Player 2")]
        [Export] private TextureRect P2Portrait;
        [Export] private TextureProgressBar P2Health;
        [Export] private TextureProgressBar P2LostHealth;
        [Export] private TextureProgressBar P2RecoveryHealth;
        [Export] private TextureProgressBar P2Burst;
        [Export] private RoundsCounter P2Rounds;
        [Export] private ComboCounter P2Combo;
        [Export] private Label P2Name;
        [Export] private HitNotificationController P2Notif;

        [ExportCategory("Extra")]
        [Export] private Label Timer;
        [Export] private Label P1Debug;
        [Export] private Label P2Debug;

        //The HUD is authored on a 1560x720 grid, which is 16:9 and nothing else. On a narrower
        //screen the cluster kept its authored offsets, so the portraits slid under the screen
        //edges, the combo counters lost their first digits and the hit lines started off-screen.
        //Everything the HUD draws hangs off three nodes, so one uniform scale of those three
        //keeps the authored look and makes it fit any width. It never scales up past the design
        //size, so a 16:9 screen looks exactly as it did.
        private const float DesignWidth = 1560f;
        private const float DesignHeight = 720f;

        private Control healthBars;
        private Control comboCounters;
        private Control p1Notifications;
        private Control p2Notifications;

        public override void _Ready()
        {
            base._Ready();
            healthBars = GetNodeOrNull<Control>("HealthBars");
            comboCounters = GetNodeOrNull<Control>("ComboCounters");
            p1Notifications = GetNodeOrNull<Control>("P1HitNotifications");
            p2Notifications = GetNodeOrNull<Control>("P2HitNotifications");
            GetViewport().SizeChanged += LayoutHud;
            LayoutHud();
            //A name is drawn at double size inside a box that is only as wide as its lane, so a
            //long one used to spill straight through the timer plate and into the other side's
            //name. Fit each name to its own box instead, whatever the name is.
            //The lane each name has is the box it is authored in, measured before any name is
            //written into it: a label grows to hold its text, so measuring it afterwards would
            //always say the text fits.
            //A long name must never push its box outward. Player 1's box keeps its left edge and
            //grows away from the centre, player 2's keeps its right edge, so a name can never
            //reach the portrait on the outside or the timer on the inside.
            if (P1Name != null) P1Name.GrowHorizontal = Control.GrowDirection.End;
            if (P2Name != null) P2Name.GrowHorizontal = Control.GrowDirection.Begin;
            nameLaneP1 = P1Name != null ? P1Name.Size.X : 0f;
            nameLaneP2 = P2Name != null ? P2Name.Size.X : 0f;
            if (P1Name != null) P1Name.MinimumSizeChanged += () => FitName(P1Name, nameLaneP1);
            if (P2Name != null) P2Name.MinimumSizeChanged += () => FitName(P2Name, nameLaneP2);
            FitName(P1Name, nameLaneP1);
            FitName(P2Name, nameLaneP2);
        }

        public override void _ExitTree()
        {
            if (GetViewport() != null) GetViewport().SizeChanged -= LayoutHud;
        }

        private void LayoutHud()
        {
            Vector2 view = GetViewportRect().Size;
            if (view.X <= 0f || view.Y <= 0f) return;
            float scale = Mathf.Min(view.X / DesignWidth, view.Y / DesignHeight);
            scale = Mathf.Min(scale, 1f);
            //Scaling the HUD root rather than its three groups keeps every element in the same
            //relationship it has on 16:9, so nothing drifts into the frame edges on its own.
            PivotOffset = Vector2.Zero;
            Scale = new Vector2(scale, scale);
            //The notification line and the combo counter were authored flush with the left edge,
            //so their first letter touched the screen. They take the same 8-unit margin as the
            //rest of the HUD. Only the left edge moves: the right-hand groups are anchored to the
            //right and stay where they are.
            float margin = 8f * UiScale.Dp;
            if (p1Notifications != null) p1Notifications.OffsetLeft = margin;
            if (comboCounters != null) comboCounters.OffsetLeft = margin;
        }

        private static void ApplyScale(Control c, float scale)
        {
            if (c == null) return;
            c.PivotOffset = Vector2.Zero;
            c.Scale = new Vector2(scale, scale);
        }

        public void Setup(SakugaActor[] fighters)
        {
            //The HUD text is part of the interface, so it takes the game's type set like every
            //other screen: the names by role, the timer in the same face at its display size.
            if (P1Name != null) MenuSkin.LabelText(P1Name, MenuSkin.Cream);
            if (P2Name != null) MenuSkin.LabelText(P2Name, MenuSkin.Cream);
            if (Timer != null) MenuSkin.PlateText(Timer, MenuSkin.Cream);
            if (P1Debug != null) MenuSkin.LabelText(P1Debug, MenuSkin.Muted);
            if (P2Debug != null) MenuSkin.LabelText(P2Debug, MenuSkin.Muted);
            P1Health.MaxValue = fighters[0].Data.MaxHealth;
            P2Health.MaxValue = fighters[1].Data.MaxHealth;
            P1LostHealth.MaxValue = fighters[0].Data.MaxHealth;
            P2LostHealth.MaxValue = fighters[1].Data.MaxHealth;
            P1RecoveryHealth.MaxValue = fighters[0].Data.MaxHealth;
            P2RecoveryHealth.MaxValue = fighters[1].Data.MaxHealth;

            P1Burst.MaxValue = fighters[0].Data.MaxBurst;
            P2Burst.MaxValue = fighters[1].Data.MaxBurst;
            
            //A fighter with no portrait art gets an empty slot, never a leftover placeholder image.
            //The rects are fixed-offset children of HealthBars, not container cells, so an empty
            //slot keeps its exact size and the real fighters' plates do not move.
            P1Portrait.Texture = fighters[0].Data.Profile.Portrait;
            P1Portrait.Visible = P1Portrait.Texture != null;
            P1Name.Text = fighters[0].Data.Profile.ShortName;

            P2Portrait.Texture = fighters[1].Data.Profile.Portrait;
            P2Portrait.Visible = P2Portrait.Texture != null;
            //The right-hand portrait faces the opponent, which is the left of the screen.
            P2Portrait.FlipH = true;
            P2Name.Text = fighters[1].Data.Profile.ShortName;

            FitName(P1Name, nameLaneP1);
            FitName(P2Name, nameLaneP2);

            P1Rounds.Setup();
            P2Rounds.Setup();
        }

        //The authored size of a name, and the widest it may draw: its own box. A name that fits
        //keeps the authored size exactly, so ordinary names look unchanged; a longer one shrinks
        //just enough to stay inside the box, and the two names can never meet.
        private const float NameAuthoredScale = 2f;

        private float nameLaneP1, nameLaneP2;

        private void FitName(Label label, float boxWidth)
        {
            if (boxWidth <= 0f) { label.Scale = new Vector2(NameAuthoredScale, NameAuthoredScale); return; }
            Font font = label.GetThemeFont("font");
            int fontSize = label.GetThemeFontSize("font_size");
            string text = label.Text ?? "";
            if (font == null || fontSize <= 0 || text.Length == 0)
            {
                label.Scale = new Vector2(NameAuthoredScale, NameAuthoredScale);
                return;
            }
            float textWidth = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
            float scale = NameAuthoredScale;
            if (textWidth > boxWidth) scale = NameAuthoredScale * boxWidth / textWidth;
            label.Scale = new Vector2(scale, scale);
        }

        public void UpdateHealthBars(SakugaActor[] fighters, GameMonitor monitor)
        {
            var P1HealthComp = fighters[0].Parameters.Health;
            var P2HealthComp = fighters[1].Parameters.Health;
            var P1BurstComp = fighters[0].Parameters.BurstGauge;
            var P2BurstComp = fighters[1].Parameters.BurstGauge;

            P1Health.Value = P1HealthComp.CurrentValue;
            P2Health.Value = P2HealthComp.CurrentValue;
            P1LostHealth.Value = P1HealthComp.LostValue;
            P2LostHealth.Value = P2HealthComp.LostValue;
            P1RecoveryHealth.Value = P1HealthComp.CurrentValue + P1HealthComp.RecoverableValue;
            P2RecoveryHealth.Value = P2HealthComp.CurrentValue + P2HealthComp.RecoverableValue;
            //A fighter with no burst gauge used to throw here on every HUD update.
            if (P1BurstComp != null) P1Burst.Value = P1BurstComp.CurrentValue;
            if (P2BurstComp != null) P2Burst.Value = P2BurstComp.CurrentValue;

            UpdateTimer(monitor);

            P1Rounds.ShowRounds(monitor.VictoryCounter[0]);
            P2Rounds.ShowRounds(monitor.VictoryCounter[1]);

            //The combo count lives on the attacker's tracker now; the stun bar still reads the
            //fighter who is being comboed, so the plate reads exactly as it did.
            P1Combo.Visible = fighters[0].Parameters.Tracker.HitCombo > 0;
            P2Combo.Visible = fighters[1].Parameters.Tracker.HitCombo > 0;

            P1Combo.UpdateCounter((int)fighters[1].Hitstun.TimeLeft, fighters[0].Parameters.Tracker);
            P2Combo.UpdateCounter((int)fighters[0].Hitstun.TimeLeft, fighters[1].Parameters.Tracker);

            UpdateDebug(fighters);
        }

        public void UpdateDebug(SakugaActor[] fighters)
        {
            if (P1Debug.Visible) P1Debug.Text = fighters[0].DebugInfo();
            if (P2Debug.Visible) P2Debug.Text = fighters[1].DebugInfo();
        }

        public void UpdateTimer(GameMonitor monitor)
        {
            if (monitor.ClockLimit < 0)
            {
                Timer.Text = "--";
                return;
            }
            int time = monitor.Clock / GlobalVariables.TicksPerSecond;
            time = Mathf.Clamp(time, 0, monitor.ClockLimit);
            Timer.Text = time.ToString();
        }

        public void UpdateHitNotifications(HitNotifications[] notifs)
        {
            P1Notif.View(notifs[0].Elements);
            P2Notif.View(notifs[1].Elements);
        }
    }
}
