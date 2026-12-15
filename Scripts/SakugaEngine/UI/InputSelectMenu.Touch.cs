using Godot;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    public partial class InputSelectMenu
    {
        private void SetupTouch()
        {
            if (true)
                AddChild(new TouchButtons(SideButtons));
        }

        //A touch player is "keyboard 1": left and right pick the side, exactly as the keys do.
        //The plates come from the shared TouchButtons constants, so BACK is the same plate here
        //as it is on the select screens. It used to be a 52-unit square, which is narrower than
        //the word BACK and cut the K off the end of it.
        private IEnumerable<TouchButton> SideButtons(TouchSpace space)
        {
            float dp = space.Dp;
            Rect2 safe = space.Safe;
            Vector2 arrowSize = Vector2.One * TouchButtons.ArrowCell * dp;
            Vector2 plateSize = new Vector2(TouchButtons.PlateW, TouchButtons.PlateH) * dp;
            float middle = safe.GetCenter().Y - arrowSize.Y / 2;
            //Each arrow keeps its outer edge 20 units from the screen edge, which is where the
            //two arrows already sat; only the square itself is the shared 40-unit arrow plate.
            float left = safe.Position.X + TouchButtons.Inset * dp;
            float right = safe.End.X - (TouchButtons.Inset + TouchButtons.ArrowCell) * dp;
            float band = safe.End.Y - (TouchButtons.Inset + TouchButtons.PlateH) * dp;

            yield return new(new Rect2(left, middle, arrowSize), "<", new[] { "k1_left" });
            yield return new(new Rect2(right, middle, arrowSize), ">", new[] { "k1_right" });
            yield return new(new Rect2(left, band, plateSize), "BACK", new[] { "k1_return" });
            yield return new(new Rect2(safe.End.X - (TouchButtons.Inset + TouchButtons.PlateW) * dp, band, plateSize), "OK", new[] { "k1_accept" });
        }
    }
}
