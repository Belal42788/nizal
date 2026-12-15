using Godot;

namespace SakugaEngine.UI
{
    /// <summary>
    /// The one conversion from the 800x360 design grid to screen pixels. Every screen, plate and
    /// font size reads the scale from here; nothing works it out for itself. It is recomputed from
    /// the root viewport when the window changes size, and it answers for a node that is not in
    /// the tree yet, which is what a screen needs when it sizes a label before adding it.
    /// </summary>
    public static class UiScale
    {
        public const float GridWidth = 800f;
        public const float GridHeight = 360f;

        private static Vector2 _view = new Vector2(GridWidth, GridHeight);
        private static float _dp = 1f;
        private static bool _hooked;

        /// <summary>Screen pixels per grid unit: the smaller of the two axis ratios, so the whole grid always fits.</summary>
        public static float Dp { get { Refresh(); return _dp; } }

        /// <summary>The viewport the UI is being laid out in.</summary>
        public static Vector2 View { get { Refresh(); return _view; } }

        /// <summary>Left edge of the grid, which is centred across the width and top-aligned.</summary>
        public static float OffsetX { get { Refresh(); return (_view.X - GridWidth * _dp) * 0.5f; } }

        /// <summary>The grid itself, in screen pixels.</summary>
        public static Rect2 Safe { get { Refresh(); return new Rect2(OffsetX, 0, GridWidth * _dp, GridHeight * _dp); } }

        /// <summary>Screen pixels per canvas pixel: 1.5 at a 2340x1080 window with a 1560x720 canvas.</summary>
        public static float PhysicalScale
        {
            get
            {
                Refresh();
                if (Engine.GetMainLoop() is not SceneTree tree || tree.Root == null) return 1f;
                Vector2 window = tree.Root.Size;
                if (window.X <= 0f || _view.X <= 0f) return 1f;
                float scale = window.X / _view.X;
                return scale <= 0f ? 1f : scale;
            }
        }

        /// <summary>
        /// A font size in canvas pixels, snapped to a whole number of screen pixels so the pixel
        /// font stays crisp. Every role goes through here.
        /// </summary>
        public static int SnapPx(float canvasPx)
        {
            float physical = canvasPx * PhysicalScale;
            float snapped = Mathf.Max(8f, Mathf.Round(physical / 8f) * 8f);
            return Mathf.Max(1, Mathf.RoundToInt(snapped / PhysicalScale));
        }

        public static Vector2 Grid(float x, float y) { Refresh(); return new Vector2(OffsetX + x * _dp, y * _dp); }
        public static Vector2 GridSize(float w, float h) { Refresh(); return new Vector2(w * _dp, h * _dp); }

        public static void Refresh()
        {
            if (Engine.GetMainLoop() is not SceneTree tree) return;
            Window root = tree.Root;
            if (root == null) return;
            if (!_hooked)
            {
                _hooked = true;
                root.SizeChanged += () => Set(root.GetVisibleRect().Size);
            }
            Vector2 size = root.GetVisibleRect().Size;
            if (size != _view) Set(size);
        }

        public static void Set(Vector2 view)
        {
            if (view.X <= 0f || view.Y <= 0f) return;
            _view = view;
            _dp = Mathf.Min(view.X / GridWidth, view.Y / GridHeight);
            if (_dp <= 0f) _dp = 1f;
        }
    }
}
