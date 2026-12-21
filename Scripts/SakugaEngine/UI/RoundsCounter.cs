using Godot;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    public partial class RoundsCounter : Control
    {
        [Export] private int RoundsLimit = 2;
        //The scene assigns this as an array of node paths, but a plain C# array export of
        //nodes is not populated when the scene is loaded from an exported pack: it arrived
        //null on every match start and Setup threw, which stopped the offline session from
        //starting at all. The pips are this node's own children, so they are resolved from
        //the tree instead of trusting the export; the export stays as an override if it
        //ever does arrive populated.
        [Export] public Control[] RoundViews;

        private List<Control> views;

        private List<Control> Views()
        {
            if (views != null) return views;
            views = new List<Control>();
            if (RoundViews != null)
            {
                foreach (Control view in RoundViews)
                    if (view != null) views.Add(view);
            }
            if (views.Count == 0)
            {
                //Children are authored Round1..RoundN, but the container may list them in
                //reverse for the mirrored side, so order by name, not by child index.
                var children = new List<Control>();
                foreach (Node child in GetChildren())
                    if (child is Control control) children.Add(control);
                children.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                views.AddRange(children);
            }
            return views;
        }

        private int Limit() => Mathf.Min(RoundsLimit, Views().Count);

        // Called when the node enters the scene tree for the first time.
        public void Setup()
        {
            views = null; //re-resolve: a rematch rebuilds the HUD scene
            for (int i = 0; i < Limit(); i++)
                Views()[i].Visible = false;
        }

        public void ShowRounds(int roundsCount)
        {
            for (int i = 0; i < Limit(); i++)
                Views()[i].Visible = i < roundsCount;
        }
    }
}
