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
            if (Monitor == null || Match.SelectedModeSettings.PauseMode == PauseMode.LOCK) yield break;
            if (Monitor.MatchState != MatchState.ROUND_RUNNING) yield break;

            float size = 48 * space.Dp;

            Vector2 position = new Vector2(space.Safe.GetCenter().X - size / 2, space.Safe.Position.Y + 62 * space.Dp);
            yield return new(new Rect2(position, size, size), "II", new[] { "pause" });
        }

        //The results screen leaves on ui_accept, so a tap presses that
        private IEnumerable<TouchButton> ResultButtons(TouchSpace space)
        {
            if (Monitor == null || Monitor.MatchState != MatchState.RESULTS) yield break;

            if (resultsShownAt == 0)
            {
                resultsShownAt = Time.GetTicksMsec();
                touchControls.Visible = false;
            }
            if (Time.GetTicksMsec() - resultsShownAt < ResultsGuardMsec) yield break;

            //Inside the grid's fixed inner margin, like every other plate, so a rounded corner
            //or the gesture strip cannot sit on top of it.
            //The same plate the menus use for BACK and OK, so this one is not sized by its own luck.
            Vector2 size = new Vector2(TouchButtons.PlateW, TouchButtons.PlateH) * space.Dp;
            string[] accept = { "ui_accept" };
            Vector2 corner = new Vector2(
                space.Safe.End.X - (TouchButtons.Inset + TouchButtons.PlateW) * space.Dp,
                space.Safe.End.Y - (TouchButtons.Inset + TouchButtons.PlateH) * space.Dp);
            yield return new(new Rect2(corner, size), "OK", accept);
            //The rest of the screen is an unlabelled target for the same action
            yield return new(new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size), null, accept);
        }
    }
}
