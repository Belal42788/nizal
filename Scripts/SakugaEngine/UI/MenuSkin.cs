using Godot;

namespace SakugaEngine.UI
{
    /// <summary>
    /// The shared look for the two stock menu screens. Same ink backdrop, same plate and
    /// same lettering as the select screens, so nothing reads as an untouched engine dialog.
    /// </summary>
    public static class MenuSkin
    {
        public static readonly Color Ink = new Color(0.129f, 0.110f, 0.078f, 1f);
        public static readonly Color InkDeep = new Color(0.043f, 0.039f, 0.031f, 1f);
        public static readonly Color Gold = new Color(0.478f, 0.341f, 0.094f, 1f);
        public static readonly Color Cream = new Color(0.937f, 0.898f, 0.796f, 1f);
        public static readonly Color Muted = new Color(0.706f, 0.663f, 0.573f, 1f);
        public static readonly Color Brass = new Color(0.851f, 0.686f, 0.353f, 1f);

        //The one type set for the whole game, in the 800x360 grid units every screen is drawn on,
        //so a title is the same size on the main menu as it is on the results screen. Three roles,
        //no more: a screen picks a role, never a number. At 2340x1080 these land on 56, 40 and 32
        //screen pixels, all multiples of 8 so the pixel font stays crisp, and the smallest is
        //about 11 dp on a phone, which is the floor for readable body text.
        public const float DisplayUnits = 27;   //the round banner and the loading screen
        public const float TitleUnits = 19;
        public const float PlateUnits = 14;
        public const float LabelUnits = 11;

        public static int Px(float units) => UiScale.SnapPx(units * UiScale.Dp);

        public static void DisplayText(Control c, Color color) => Letter(c, Px(DisplayUnits), color);
        public static void TitleText(Control c, Color color) => Letter(c, Px(TitleUnits), color);
        public static void PlateText(Control c, Color color) => Letter(c, Px(PlateUnits), color);
        public static void LabelText(Control c, Color color) => Letter(c, Px(LabelUnits), color);

        private static Font pixel;

        public static Font Pixel()
        {
            pixel ??= GD.Load<Font>("res://assets/fonts/PressStart2P-Regular.ttf") ?? ThemeDB.FallbackFont;
            return pixel;
        }

        public static void Backdrop(Control screen)
        {
            TextureRect bg = new TextureRect();
            bg.Name = "SkinBackdrop";
            bg.Texture = GD.Load<Texture2D>("res://assets/ui/menu/bg_1600x720.png");
            bg.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            bg.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
            bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            bg.ZIndex = -2;
            bg.MouseFilter = Control.MouseFilterEnum.Ignore;
            screen.AddChild(bg);

            ColorRect scrim = new ColorRect();
            scrim.Name = "SkinScrim";
            scrim.Color = new Color(InkDeep.R, InkDeep.G, InkDeep.B, 0.62f);
            scrim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            scrim.ZIndex = -1;
            scrim.MouseFilter = Control.MouseFilterEnum.Ignore;
            screen.AddChild(scrim);
        }

        public static StyleBoxFlat Plate(Color fill, Color edge, int border = 1)
        {
            StyleBoxFlat box = new StyleBoxFlat();
            box.BgColor = fill;
            box.BorderColor = edge;
            box.SetBorderWidthAll(border);
            box.SetCornerRadiusAll(0);
            box.ContentMarginLeft = 14;
            box.ContentMarginRight = 14;
            box.ContentMarginTop = 6;
            box.ContentMarginBottom = 6;
            return box;
        }

        //Puts a bordered plate behind an existing flat rect without moving it.
        public static Panel PlateBehind(Control host, Control rect, Color fill, Color edge)
        {
            Panel plate = new Panel();
            plate.Name = rect.Name + "Plate";
            plate.MouseFilter = Control.MouseFilterEnum.Ignore;
            plate.AddThemeStyleboxOverride("panel", Plate(fill, edge));
            plate.Position = rect.Position;
            plate.Size = rect.Size;
            host.AddChild(plate);
            host.MoveChild(plate, rect.GetIndex());
            rect.Visible = false;
            return plate;
        }

        //The game font on its own, for text whose size is part of a display rather than a role
        //(the match timer), so no label is left in Godot's default face.
        public static void Face(Control c) => c.AddThemeFontOverride("font", Pixel());

        private static void Letter(Control c, int size, Color color)
        {
            c.AddThemeFontOverride("font", Pixel());
            c.AddThemeFontSizeOverride("font_size", size);
            c.AddThemeColorOverride("font_color", color);
            c.AddThemeColorOverride("font_hover_color", color);
            c.AddThemeColorOverride("font_pressed_color", color);
            c.AddThemeColorOverride("font_focus_color", color);
        }

        public static void SkinOption(OptionButton button)
        {
            button.AddThemeStyleboxOverride("normal", Plate(Ink, Gold));
            button.AddThemeStyleboxOverride("hover", Plate(Ink, Brass));
            button.AddThemeStyleboxOverride("pressed", Plate(Ink, Brass));
            button.AddThemeStyleboxOverride("focus", Plate(Ink, Brass));
            Letter(button, Px(PlateUnits), Cream);
        }

        public static void SkinButton(Button button, bool primary)
        {
            Color fill = primary ? Brass : Ink;
            Color text = primary ? InkDeep : Cream;
            button.AddThemeStyleboxOverride("normal", Plate(fill, Gold));
            button.AddThemeStyleboxOverride("hover", Plate(primary ? Brass : Ink, Brass));
            button.AddThemeStyleboxOverride("pressed", Plate(primary ? Brass : Ink, Brass));
            button.AddThemeStyleboxOverride("focus", Plate(primary ? Brass : Ink, Brass));
            Letter(button, Px(PlateUnits), text);
        }
    }
}
