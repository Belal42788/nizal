using Godot;
using System;

namespace SakugaEngine.Resources
{
    [GlobalClass]
    public partial class FighterProfile : Resource
    {
        [Export] public string FighterName;
        [Export] public string ShortName;
        [Export] public Texture2D Render;
        //Full-body idle frame shown on the select screens' side panels. Taken from the fighter's
        //own Idle animation, first frame, so the panels and the fight agree on the pose.
        [Export] public Texture2D SelectRender;
        [Export] public Texture2D Portrait;
        [Export] public Texture2D VictoryRender;
        [Export] public Texture2D OnlineIcon;
        [Export(PropertyHint.MultilineText)] public string Bio;
        //Placeholder art is not drawn large on the select screen
        [Export] public bool PlaceholderArt = false;
        [Export] public int AutoStage = 0;
        [Export] public int AutoBGM = 0;
    }
}
