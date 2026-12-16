using Godot;

namespace SakugaEngine.UI
{
    //The VS screen is authored for one canvas width, and the phone is not that width: the title ran
    //off both edges and the two names grew into each other in the middle. Both are sized from the
    //screen here, so a long name and a narrow phone are the same case as a short name and a wide one.
    public partial class VsScreenFit : Control
    {
        private const float Margin = 26f;
        private const float MiddleGap = 28f;
        private const int MaxTitleFont = 75;
        private const int MaxNameFont = 50;

        private string _lastP1 = "";
        private string _lastP2 = "";

        public override void _Ready()
        {
            GetViewport().SizeChanged += Fit;
            Fit();
        }

        //The names arrive after this screen is built, so the first fit measures the placeholder text.
        //Refit whenever the text changes, which is one frame later and before the screen is read.
        public override void _Process(double delta)
        {
            Label p1 = GetNodeOrNull<Label>("P1SelectedName");
            Label p2 = GetNodeOrNull<Label>("P2SelectedName");
            string t1 = p1?.Text ?? "";
            string t2 = p2?.Text ?? "";
            if (t1 == _lastP1 && t2 == _lastP2) return;
            _lastP1 = t1;
            _lastP2 = t2;
            Fit();
        }

        private void Fit()
        {
            Vector2 size = Size;
            if (size.X <= 1f) return;

            Label title = GetNodeOrNull<Label>("Title");
            if (title != null)
            {
                title.AnchorLeft = 0f;
                title.AnchorRight = 1f;
                title.OffsetLeft = Margin;
                title.OffsetRight = -Margin;
                title.HorizontalAlignment = HorizontalAlignment.Center;
                title.ClipText = true;
                Shrink(title, size.X - Margin * 2f, MaxTitleFont);
            }

            Label p1 = GetNodeOrNull<Label>("P1SelectedName");
            if (p1 != null)
            {
                p1.AnchorLeft = 0f;
                p1.AnchorRight = 0.5f;
                p1.OffsetLeft = Margin;
                p1.OffsetRight = -MiddleGap * 0.5f;
                p1.HorizontalAlignment = HorizontalAlignment.Left;
                p1.ClipText = true;
                Shrink(p1, size.X * 0.5f - Margin - MiddleGap * 0.5f, MaxNameFont);
            }

            Label p2 = GetNodeOrNull<Label>("P2SelectedName");
            if (p2 != null)
            {
                p2.AnchorLeft = 0.5f;
                p2.AnchorRight = 1f;
                p2.OffsetLeft = MiddleGap * 0.5f;
                p2.OffsetRight = -Margin;
                p2.HorizontalAlignment = HorizontalAlignment.Right;
                p2.ClipText = true;
                Shrink(p2, size.X * 0.5f - Margin - MiddleGap * 0.5f, MaxNameFont);
            }
        }

        //Down to the size that fits, and no further: a name that still does not fit at the smallest
        //size is clipped inside its own lane rather than allowed into the other one.
        private static void Shrink(Label label, float available, int maxFont)
        {
            Font font = label.GetThemeFont("font") ?? ThemeDB.FallbackFont;
            int size = maxFont;
            if (font != null)
            {
                while (size > 10 && font.GetStringSize(label.Text, HorizontalAlignment.Left, -1, size).X > available)
                    size -= 1;
            }
            label.AddThemeFontSizeOverride("font_size", size);
        }
    }
}
