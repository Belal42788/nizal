using Godot;
using System.Collections.Generic;
using SakugaEngine.Global;
using SakugaEngine.UI;

namespace SakugaEngine.Game
{
    public partial class GameManager
    {
        //Top centre, under the timer, clear of both thumbs
        private IEnumerable<TouchButton> PauseButtons(TouchSpace space)
        {
            if (Monitor == null || Match.SelectedModeSettings.PauseMode == PauseMode.LOCK) yield break;
            if (Monitor.MatchState != MatchState.ROUND_RUNNING) yield break;

            float size = 48 * space.Dp;

            Vector2 position = new Vector2(space.Safe.GetCenter().X - size / 2, space.Safe.Position.Y + 62 * space.Dp);
            yield return new(new Rect2(position, size, size), "II", new[] { "pause" });
        }
    }
}
