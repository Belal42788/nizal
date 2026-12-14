using Godot;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    public partial class InputSelectMenu
    {
        private void SetupTouch()
        {
            if (DisplayServer.IsTouchscreenAvailable())
                AddChild(new TouchButtons(SideButtons));
        }

        //A touch player is "keyboard 1": left and right pick the side, exactly as the keys do
        private IEnumerable<TouchButton> SideButtons(TouchSpace space)
        {

            Vector2 size = Vector2.One * 52 * space.Dp;
            Rect2 safe = space.Safe;
            float middle = safe.GetCenter().Y - size.Y / 2;

            yield return new(new Rect2(safe.Position.X, middle, size), "<", new[] { "k1_left" });
            yield return new(new Rect2(safe.End.X - size.X, middle, size), ">", new[] { "k1_right" });
            yield return new(new Rect2(safe.Position.X, safe.End.Y - size.Y, size), "BACK", new[] { "k1_return" });
            yield return new(new Rect2(safe.End - size, size), "OK", new[] { "k1_accept" });
        }
    }
}
