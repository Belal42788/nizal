using Godot;
using System.Collections.Generic;
using SakugaEngine.Global;
using SakugaEngine.UI;

namespace SakugaEngine.Game
{
    public partial class GameManager
    {
        //Stops a player who is still mashing from skipping the results unseen
        private const ulong ResultsGuardMsec = 1000;

        private TouchControls touchControls;
        private ulong resultsShownAt;

        //Top centre, under the timer, clear of both thumbs
        private IEnumerable<TouchButton> PauseButtons(TouchSpace space)
        {
            if (Monitor == null || !Match.AllowsPause) yield break;
            if (Monitor.MatchState != MatchState.ROUND_RUNNING) yield break;
            //The pause menu is already up: a second plate over it would be a trap, not a control.
            if (paused) yield break;

            float size = 48 * space.Dp;

            Vector2 position = new Vector2(space.Safe.GetCenter().X - size / 2, space.Safe.Position.Y + 62 * space.Dp);
            yield return new(new Rect2(position, size, size), "II", new[] { "pause" });
        }

        //The results screen offers REMATCH and LEAVE, so a tap presses the action its plate stands
        //for. There is no unlabelled target over the rest of the screen any more: a tap that missed
        //a plate used to leave the match.
        private IEnumerable<TouchButton> ResultButtons(TouchSpace space)
        {
            if (Monitor == null || Monitor.MatchState != MatchState.RESULTS) yield break;

            if (resultsShownAt == 0)
            {
                resultsShownAt = Time.GetTicksMsec();
                touchControls.Visible = false;
            }
            if (Time.GetTicksMsec() - resultsShownAt < ResultsGuardMsec) yield break;

            //The plates are the ones LayoutResults draws on the 800x360 grid, so a tap lands on the
            //words it belongs to instead of on a plate sized by its own luck.
            float dp = space.Dp;
            float left = UiScale.OffsetX + 240 * dp;
            float top = 318 * dp;
            Vector2 size = new Vector2(150, 36) * dp;
            yield return new(new Rect2(new Vector2(left, top), size), null, new[] { "ui_accept" });
            yield return new(new Rect2(new Vector2(left + 170 * dp, top), size), null, new[] { "ui_cancel" });
        }
    }
}
