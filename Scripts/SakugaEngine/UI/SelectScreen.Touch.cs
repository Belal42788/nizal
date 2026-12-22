using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using SakugaEngine.Global;

namespace SakugaEngine.UI
{
    public partial class SelectScreen
    {
        //Every plate is measured in the same 800x360 grid units the screens are drawn on, so a
        //plate is anchored to the layout instead of to the screen's dpi. The numbers below are
        //the layout constants: nothing here is derived from the lettering or from the device.
        //The arrow, plate and margin constants live in TouchButtons, so this screen and Input
        //Select size their plates from one set of numbers instead of two.
        private const float BandY = 306;    //top of the control band under the stage strip

        private void SetupTouch()
        {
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

            float dp = space.Dp;
            Rect2 safe = space.Safe;
            float arrow = TouchButtons.ArrowCell * dp;

            //Arrows either side of the card row, as the design has them. The row is a
            //single line, so up and down had nothing to do; the cross is gone with them.
            if (charactersContainer != null)
            {
                Rect2 row = charactersContainer.GetGlobalRect();
                float arrowY = row.Position.Y + row.Size.Y / 2f - arrow / 2f;
                yield return new(new Rect2(row.Position.X - arrow - 12 * dp, arrowY, arrow, arrow), "<", new[] { prefix + "_left" });
                yield return new(new Rect2(row.End.X + 12 * dp, arrowY, arrow, arrow), ">", new[] { prefix + "_right" });
            }

            //FIGHT is the confirm now, so OK is gone. Give its visible plate an explicit
            //touch zone as well as the Button underneath: on Android the Button did not
            //receive the tap, while every TouchButtons plate did. The zone sends the same
            //accept action as the keyboard, for whichever side is still choosing.
            if (fightButton != null)
            {
                //Under canvas-expand the plate can draw below the Button's global rect
                //(seen at 1280x720: rect at y556, plate at y612), so the touch zone
                //covers both instead of trusting either coordinate alone.
                Rect2 fightRect = fightButton.GetGlobalRect();
                yield return new(
                    new Rect2(fightRect.Position - new Vector2(0, 24), fightRect.Size + new Vector2(0, 96)),
                    null, new[] { prefix + "_accept" });
            }

            //One small back stays, in the band under
            //the panels, because the screen needs a way out that does not depend on the
            //Android system back button.
            yield return new(new Rect2(
                safe.Position.X + (800 - TouchButtons.Inset - TouchButtons.PlateW) * dp,
                safe.Position.Y + BandY * dp,
                TouchButtons.PlateW * dp, TouchButtons.PlateH * dp), "BACK", new[] { prefix + "_return" });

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

            float dp = space.Dp;
            Rect2 safe = space.Safe;
            float arrow = TouchButtons.ArrowCell * dp;

            //The stage card is the 248-wide slot at 276 in the middle of the grid, so the arrows
            //go in the two gaps between it and the portrait panels, level with its middle.
            float arrowY = safe.Position.Y + 100 * dp;
            yield return new(new Rect2(safe.Position.X + 226 * dp, arrowY, arrow, arrow), "<", new[] { prefix + "_left" });
            yield return new(new Rect2(safe.Position.X + 534 * dp, arrowY, arrow, arrow), ">", new[] { prefix + "_right" });

            //One control band under the strip. The strip is lifted clear of it in BuildStageLayout,
            //so no plate sits on a stage cell and no plate hides behind the P2 portrait panel.
            float band = safe.Position.Y + BandY * dp;
            Vector2 plate = new Vector2(TouchButtons.PlateW * dp, TouchButtons.PlateH * dp);
            yield return new(new Rect2(safe.Position.X + TouchButtons.Inset * dp, band, plate), "BACK", new[] { prefix + "_return" });
            //The song keys carry the longest labels on the band, so they get their own width and
            //fixed gaps: at the shared 100 they ran into each other and into the OK plate.
            Vector2 songPlate = new Vector2(TouchButtons.SongPlateW * dp, TouchButtons.PlateH * dp);
            yield return new(new Rect2(safe.Position.X + 420 * dp, band, songPlate), "SONG -", new[] { prefix + "_up" });
            yield return new(new Rect2(safe.Position.X + 546 * dp, band, songPlate), "SONG +", new[] { prefix + "_down" });
            yield return new(new Rect2(safe.Position.X + (800 - TouchButtons.Inset - TouchButtons.PlateW) * dp, band, plate), "OK", new[] { prefix + "_accept" });

            for (int i = 0; i < stageButtons.Length; i++)
            {
                int delta = i - 2 - StageSelected;
                string key = prefix + (delta > 0 ? "_right" : "_left");
                yield return new(stageButtons[i].GetGlobalRect(), null, Enumerable.Repeat(key, Math.Abs(delta)).ToArray());
            }

        }
    }
}
