using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using SakugaEngine.Global;

namespace SakugaEngine.UI
{
    public partial class SelectScreen
    {
        private void SetupTouch()
        {
            if (DisplayServer.IsTouchscreenAvailable())
                AddChild(new TouchButtons(SelectButtons));
        }


        private IEnumerable<TouchButton> SelectButtons(TouchSpace space)
        {
            if (AllSet) return Enumerable.Empty<TouchButton>();
            return SelectionMode == CharacterSelectMode.STAGE_SELECT ? StageButtons(space) : CharacterButtons(space);
        }

        private IEnumerable<TouchButton> CharacterButtons(TouchSpace space)
        {
            //One finger drives whichever side is still choosing
            bool second = P1State == CharacterSelectState.DONE;
            string prefix = second ?
                (PlayerSelection != CharacterSelectStyle.PLAYER1 ? p2Prefix : p1Prefix) :
                (PlayerSelection != CharacterSelectStyle.PLAYER2 ? p1Prefix : p2Prefix);
            CharacterSelectState state = second ? P2State : P1State;

            Vector2 size = Vector2.One * 52 * space.Dp;

            float step = 62 * space.Dp;
            Rect2 safe = space.Safe;
            float x = safe.Position.X;
            float y = safe.End.Y - size.Y;

            //Cursor keys, then confirm and back
            yield return new(new Rect2(x + step, y - step, size), "^", new[] { prefix + "_up" });
            yield return new(new Rect2(x, y, size), "<", new[] { prefix + "_left" });
            yield return new(new Rect2(x + step, y, size), "v", new[] { prefix + "_down" });
            yield return new(new Rect2(x + step * 2, y, size), ">", new[] { prefix + "_right" });
            yield return new(new Rect2(safe.End - size, size), "OK", new[] { prefix + "_accept" });
            yield return new(new Rect2(safe.End.X - size.X, y - step, size), "BACK", new[] { prefix + "_return" });

            if (state == CharacterSelectState.SELECTING_CHARACTER)
            {
                int selected = second ? P2Selected : P1Selected;

                for (int i = 0; i < characterButtons.Length; i++)
                    yield return new(characterButtons[i].GetGlobalRect(), null, GridPath(prefix, selected, i));
            }
            else if (state == CharacterSelectState.SELECTING_COLOR)
            {
                ColorSelectMenu menu = second ? P2ColorSelect : P1ColorSelect;
                Rect2 view = menu.GetNode<Control>("ScrollContainer").GetGlobalRect();
                var colors = menu.GetNode("ScrollContainer/Contents").GetChildren();
                int selected = second ? P2ColorSelected : P1ColorSelected;

                for (int i = 0; i < colors.Count; i++)
                {
                    Control element = (Control)colors[i];
                    //The rows are 45 units tall, which is under 48 dp on a phone
                    element.CustomMinimumSize = new Vector2(300, Mathf.Max(45, 48 * space.Dp));


                    Rect2 area = element.GetGlobalRect();
                    if (!view.HasPoint(area.GetCenter())) continue;
                    string key = prefix + (i > selected ? "_down" : "_up");
                    yield return new(area, null, Enumerable.Repeat(key, Math.Abs(i - selected)).ToArray());
                }
            }
        }

        //Up first, then sideways, then down, so no step lands on a missing cell
        private string[] GridPath(string prefix, int from, int to)
        {
            int columns = charactersContainer.Columns;
            int rows = to / columns - from / columns;
            int cells = to % columns - from % columns;

            var path = new List<string>();

            path.AddRange(Enumerable.Repeat(prefix + "_up", Math.Max(-rows, 0)));
            path.AddRange(Enumerable.Repeat(prefix + (cells > 0 ? "_right" : "_left"), Math.Abs(cells)));
            path.AddRange(Enumerable.Repeat(prefix + "_down", Math.Max(rows, 0)));
            return path.ToArray();
        }

        private IEnumerable<TouchButton> StageButtons(TouchSpace space)
        {
            string prefix = isPlayer1SelectingStage ?
                (PlayerSelection != CharacterSelectStyle.PLAYER2 ? p1Prefix : p2Prefix) :
                (PlayerSelection != CharacterSelectStyle.PLAYER1 ? p2Prefix : p1Prefix);

            Vector2 size = Vector2.One * 52 * space.Dp;
            float step = 62 * space.Dp;
            Rect2 safe = space.Safe;
            float right = safe.End.X - size.X;

            float middle = safe.GetCenter().Y - size.Y / 2;

            //Kept to the edges so the stage row stays clear
            yield return new(new Rect2(safe.Position.X, middle, size), "<", new[] { prefix + "_left" });
            yield return new(new Rect2(right, middle, size), ">", new[] { prefix + "_right" });
            yield return new(new Rect2(right, middle - step * 2, size), "SONG -", new[] { prefix + "_up" });
            yield return new(new Rect2(right, middle - step, size), "SONG +", new[] { prefix + "_down" });
            yield return new(new Rect2(safe.Position.X, safe.End.Y - size.Y, size), "BACK", new[] { prefix + "_return" });
            yield return new(new Rect2(safe.End - size, size), "OK", new[] { prefix + "_accept" });

            for (int i = 0; i < stageButtons.Length; i++)
            {
                int delta = i - 2 - StageSelected;
                string key = prefix + (delta > 0 ? "_right" : "_left");
                yield return new(stageButtons[i].GetGlobalRect(), null, Enumerable.Repeat(key, Math.Abs(delta)).ToArray());
            }

        }
    }
}
