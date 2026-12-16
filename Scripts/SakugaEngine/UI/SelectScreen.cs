using Godot;
using SakugaEngine.Global;
using SakugaEngine.Resources;
using SakugaEngine.Utils;

namespace SakugaEngine.UI
{
    public partial class SelectScreen : Control
    {
        [ExportCategory("Settings")]
        [Export] private MatchSettings Match;
        [Export] private FighterList fightersList;
        [Export] private StageList stagesList;
        [Export] private BGMList songsList;
        [Export] private CharacterSelectStyle PlayerSelection;
        [Export] private CharacterSelectMode SelectionMode;
        [Export] private Control CharSelectMode;
        [Export] private Control StageSelectMode;
        [Export] private int P1Selected = 0;
        [Export] private int P2Selected = 0;
        [Export] private int P1ColorSelected = 0;
        [Export] private int P2ColorSelected = 0;
        [Export] private int StageSelected = -2;
        [Export] private int BGMSelected = -2;
        [Export] private bool SinglePlayerSelection;
        [Export] private bool AllowSelectStage = true;
        [Export] private string destination = "res://Scenes/TestScene.tscn";
        [Export] private string returnTo = "res://Scenes/MainMenu.tscn";

        [ExportCategory("Character Select")]
        [Export] private TextureRect P1SelectedRender;
        [Export] private TextureRect P2SelectedRender;
        [Export] private Label P1SelectedName;
        [Export] private Label P2SelectedName;
        [Export] private TextureRect P1Cursor;
        [Export] private TextureRect P2Cursor;
        [Export] private PackedScene charactersButtonElement;
        [Export] private GridContainer charactersContainer;
        [Export] private Texture2D randomCharPortrait;
        [Export] private Texture2D randomCharRender;
        [Export] private ColorSelectMenu P1ColorSelect;
        [Export] private ColorSelectMenu P2ColorSelect;
        [Export] private InputRemapper Remapper;
        
        [ExportCategory("Stage Select")]
        [Export] private TextureRect StageSelectedRender;
        [Export] private Label StageSelectedName;
        [Export] private Label SongSelectedName;
        [Export] private Control P1SelectingStage;
        [Export] private Control P2SelectingStage;
        [Export] private Control StageCursor;
        [Export] private PackedScene stagesButtonElement;
        [Export] private HBoxContainer stagesContainer;
        [Export] private Texture2D randomStageThumbnail;
        [Export] private Texture2D autoStageThumbnail;

        //Hidden variables
        private CharacterSelectState P1State;
        private CharacterSelectState P2State;
        private bool P1Finished => P1State == CharacterSelectState.DONE;
        private bool P2Finished => P2State == CharacterSelectState.DONE;
        private bool isPlayer1SelectingStage = true;
        //Which side the character screen last styled, so the pills are only restyled when the turn
        //actually moves instead of every physics tick.
        private int turnMarkerState = -1;
        private bool AllSet = false;
        private TextureRect[] characterButtons;
        private Control[] selectionMarks;
        private Label stageTurnPill;
        private Label[] cardLabels;
        private Button fightButton;
        private Label p1Pill, cpuPill;
        private Panel portraitPlayerPanel, portraitCpuPanel, namePlayerBar, nameCpuBar;
        //Clip containers: Control.ClipContents clips children, so the portrait is cut at the
        //panel edge even when it is scaled past the panel to fill its height.
        private Control portraitPlayerClip, portraitCpuClip;
        private static readonly System.Collections.Generic.Dictionary<ulong, Rect2> usedRectCache = new();
        //The select screens place everything on the design's 800x360 grid. It has to be one
        //uniform scale, fitted to the smaller of the two axes and centred, or x and y drift
        //apart on a 20:9 phone and the panels slide under the corner buttons.
        private static float gridOffsetX;
        private bool fightPressed;
        private const float CardSide = 78f;
        private TextureRect[] stageButtons;

        private System.Random randomSelection;

        string p1Prefix;
        string p2Prefix;

        bool P1Up, P1Down, P1Left, P1Right, P1Confirm, P1Return, P1Menu, P1Options;
        bool P2Up, P2Down, P2Left, P2Right, P2Confirm, P2Return, P2Menu, P2Options;

        public override void _Ready()
        {
            base._Ready();

            //The right-hand panel shows the opponent, so it is mirrored at draw time to face P1,
            //the same rule the in-match HUD plate follows. One rect serves the character select
            //and the stage select, so both screens get it from this line.
            if (P2SelectedRender != null) P2SelectedRender.FlipH = true;

            P1Cursor.GetNode<Control>("Frame").Visible = false;
            P2Cursor.GetNode<Control>("Frame").Visible = false;

            randomSelection = new System.Random();

            if (Match.P1SelectedDevice > -1 && Match.P2SelectedDevice > -1) PlayerSelection = CharacterSelectStyle.VERSUS;
            else if (Match.P2SelectedDevice == -1) PlayerSelection = CharacterSelectStyle.PLAYER1;
            else if (Match.P1SelectedDevice == -1) PlayerSelection = CharacterSelectStyle.PLAYER2;

            p1Prefix = GlobalFunctions.GetPlayerPrefix(Match.P1SelectedDevice);
            p2Prefix = GlobalFunctions.GetPlayerPrefix(Match.P2SelectedDevice);

            //One card per roster entry. The engine's extra RANDOM card is not built: with a
            //single-entry roster its index was the array end, so it was a card with nothing
            //behind it.
            characterButtons = new TextureRect[fightersList.elements.Length];
            for (int i = 0; i < fightersList.elements.Length; i++)
            {
                TextureRect temp = charactersButtonElement.Instantiate() as TextureRect;
                temp.Name = fightersList.elements[i].Profile.ShortName + "_Portrait";
                temp.Texture = fightersList.elements[i].Profile.Portrait;
                characterButtons[i] = temp;
                charactersContainer.AddChild(temp);
                selectionMarks ??= new Control[fightersList.elements.Length];
                selectionMarks[i] = MakeSelectionMark(temp);
                cardLabels ??= new Label[fightersList.elements.Length];
                cardLabels[i] = MakeCardLabel(temp, fightersList.elements[i].Profile.ShortName.ToUpper());

                AudioManager.Instance.PlayAnnouncerClip(6);
            }

            stageButtons = new TextureRect[stagesList.elements.Length + 2];
            for (int i = -2; i < stagesList.elements.Length; i++)
            {
                TextureRect temp = stagesButtonElement.Instantiate() as TextureRect;
                if (i == -2)//Auto
                {
                    temp.Name = "Auto_Portrait";
                    temp.Texture = autoStageThumbnail;
                }
                else if (i == -1)//Random
                {
                    temp.Name = "Random_Portrait";
                    temp.Texture = randomStageThumbnail;
                }
                else if (i >= 0)
                {
                    temp.Name = stagesList.elements[i].Name + "_Portrait";
                    temp.Texture = stagesList.elements[i].Thumbnail;
                }
                stageButtons[i + 2] = temp;
                stagesContainer.AddChild(temp);
            }

            SetupTouch();
        }

        //The layout below used to run on every physics tick: five passes that
        //place panels, refit art and push a theme font size into every label.
        //It only has to run when something it depends on changes, so the tick
        //compares a cheap key and skips the work when nothing did. The viewport
        //size is in the key, so a rotation or a window resize still relayouts.
        private long layoutKey = long.MinValue;
        public int LayoutRuns;

        private long ComputeLayoutKey()
        {
            Vector2 win = GetViewport() != null ? GetViewport().GetVisibleRect().Size : Vector2.Zero;
            unchecked
            {
                long k = 17;
                k = k * 31 + (long)SelectionMode;
                k = k * 31 + P1Selected;
                k = k * 31 + P2Selected;
                k = k * 31 + (long)P1State;
                k = k * 31 + (long)P2State;
                k = k * 31 + StageSelected;
                k = k * 31 + (long)P1ColorSelected;
                k = k * 31 + (long)P2ColorSelected;
                k = k * 31 + (P1Finished ? 1 : 0);
                k = k * 31 + (P2Finished ? 1 : 0);
                k = k * 31 + (Visible ? 1 : 0);
                k = k * 31 + (CharSelectMode != null && CharSelectMode.Visible ? 1 : 0);
                k = k * 31 + (StageSelectMode != null && StageSelectMode.Visible ? 1 : 0);
                k = k * 31 + (long)System.Math.Round(UiScale.Dp * 1000.0);
                k = k * 31 + (long)System.Math.Round(UiScale.OffsetX * 1000.0);
                k = k * 31 + (long)System.Math.Round(win.X);
                k = k * 31 + (long)System.Math.Round(win.Y);
                return k;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!Visible) return;
            if (AllSet) return;
            base._PhysicsProcess(delta);

            string p1SelectPrefix = PlayerSelection != CharacterSelectStyle.PLAYER2 ? p1Prefix : p2Prefix;
            string p2SelectPrefix = PlayerSelection != CharacterSelectStyle.PLAYER1 ? p2Prefix : p1Prefix;
            
            //Player 1 inputs
            P1Up = Input.IsActionJustPressed(p1SelectPrefix + "_up");
            P1Down = Input.IsActionJustPressed(p1SelectPrefix + "_down");
            P1Left = Input.IsActionJustPressed(p1SelectPrefix + "_left");
            P1Right = Input.IsActionJustPressed(p1SelectPrefix + "_right");
            P1Confirm = Input.IsActionJustPressed(p1SelectPrefix + "_accept") || fightPressed;
            P1Return = Input.IsActionJustPressed(p1SelectPrefix + "_return");
            P1Menu = Input.IsActionJustPressed(p1SelectPrefix + "_menu");
            P1Options = Input.IsActionJustPressed(p1SelectPrefix + "_options");
            //Player 2 inputs
            P2Up = Input.IsActionJustPressed(p2SelectPrefix + "_up");
            P2Down = Input.IsActionJustPressed(p2SelectPrefix + "_down");
            P2Left = Input.IsActionJustPressed(p2SelectPrefix + "_left");
            P2Right = Input.IsActionJustPressed(p2SelectPrefix + "_right");
            P2Confirm = Input.IsActionJustPressed(p2SelectPrefix + "_accept") || fightPressed;
            P2Return = Input.IsActionJustPressed(p2SelectPrefix + "_return");
            P2Menu = Input.IsActionJustPressed(p2SelectPrefix + "_menu");
            P2Options = Input.IsActionJustPressed(p2SelectPrefix + "_options");

            switch (SelectionMode)
            {
                case CharacterSelectMode.CHARACTER_SELECT:
                    //Player 2 character selection
                    switch (P2State)
                    {
                        case CharacterSelectState.SELECTING_CHARACTER:
                            SelectCharacterP2();
                            break;
                        case CharacterSelectState.SELECTING_COLOR:
                            SelectColorP2();
                            break;
                        case CharacterSelectState.REMAPPING_INPUTS:
                            if (!Remapper.IsP2Remapping)
                                HideInputRemapperP2();
                            break;
                        case CharacterSelectState.DONE:
                            if (P2Return)
                                P2State = CharacterSelectState.SELECTING_CHARACTER;
                            break;
                    }
                    //Player 1 character selection
                    switch (P1State)
                    {
                        case CharacterSelectState.SELECTING_CHARACTER:
                            SelectCharacterP1();
                            break;
                        case CharacterSelectState.SELECTING_COLOR:
                            SelectColorP1();
                            break;
                        case CharacterSelectState.REMAPPING_INPUTS:
                            if (!Remapper.IsP1Remapping)
                                HideInputRemapperP1();
                            break;
                        case CharacterSelectState.DONE:
                            if (P1Return)
                                P1State = CharacterSelectState.SELECTING_CHARACTER;
                            break;
                    }
                    break;
                case CharacterSelectMode.STAGE_SELECT:
                    SelectStage();
                    break;
            }

            long key = ComputeLayoutKey();
            if (key == layoutKey)
            {
                fightPressed = false;
                return;
            }
            layoutKey = key;
            LayoutRuns++;

            SelectionMode = P1Finished && P2Finished ? CharacterSelectMode.STAGE_SELECT : CharacterSelectMode.CHARACTER_SELECT;
            CharSelectMode.Visible = !AllowSelectStage || SelectionMode == CharacterSelectMode.CHARACTER_SELECT;
            StageSelectMode.Visible = AllowSelectStage && SelectionMode == CharacterSelectMode.STAGE_SELECT;

            //The 128 px cursor frame with a baked-in tag is legacy art from the default
            //look and it overflowed the 78 px cards. The approved design marks the
            //selection by filling the chosen card instead, so the frame is not drawn.
            P1Cursor.Visible = false;
            P2Cursor.Visible = false;
            for (int i = 0; i < characterButtons.Length; i++)
            {
                if (selectionMarks == null || selectionMarks[i] == null) continue;
                bool p1Pick = i == P1Selected;
                bool p2Pick = i == P2Selected;
                selectionMarks[i].Visible = p1Pick || p2Pick;
                //P1 and the CPU need different colours or the two picks look identical.
                SetSelectionColor(selectionMarks[i], p1Pick ? P1SelectionColor : P2SelectionColor);
                //The cards are square and the control is taller than the art, so the
                //mark takes the card's width for both sides.
                if (cardLabels != null && cardLabels[i] != null)
                {
                    cardLabels[i].Position = new Vector2(0, characterButtons[i].Size.Y + 2);
                    cardLabels[i].Size = new Vector2(characterButtons[i].Size.X, 14);
                }
                float cardSide = characterButtons[i].Size.X;
                float cardTall = cardSide;
                Texture2D cardArt = characterButtons[i].Texture;
                if (cardArt != null && cardArt.GetWidth() > 0)
                    cardTall = cardSide * cardArt.GetHeight() / cardArt.GetWidth();
                selectionMarks[i].Size = new Vector2(cardSide, cardTall);
                LayoutSelectionMark(selectionMarks[i]);
            }

            //P1 and CPU pills sit on the portrait panels. The panels are full-screen
            //controls with the art drawn inside, so the pills are placed from the
            //design's logical 800x360 coordinates rather than from the panel's rect.
            gridOffsetX = UiScale.OffsetX;
            Vector2 logical = new Vector2(UiScale.Dp, UiScale.Dp);
            if (p1Pill == null) p1Pill = MakePill(this, "P1", true);
            if (cpuPill == null) cpuPill = MakePill(this, "P2", false);
            LayoutTurnPill(p1Pill, 0, logical);
            LayoutTurnPill(cpuPill, 1, logical);

            UpdateFightButton();
            UpdateMenuVisuals();
            //After UpdateMenuVisuals: it hides the CPU render and name in single-player,
            //and the design shows the CPU's current pick on the right panel.
            BuildPortraitPanels(logical);
            BuildStageLayout(logical);
            BuildColorListLayout(logical);
            SkinTitles();
            UpdateTurnMarker();
            fightPressed = false;
        }

        //The design puts each portrait on a bordered panel with a name bar under it,
        //and the P1/CPU pills sit on those panels. Without the panels the pills read
        //as stray labels in the corners.
        private void BuildPortraitPanels(Vector2 logical)
        {
            if (portraitPlayerPanel == null)
            {
                portraitPlayerPanel = MakePlate(this, new Color(0.129f, 0.11f, 0.078f), new Color(0.478f, 0.341f, 0.094f));
                portraitPlayerPanel.Name = "PortraitPlayerPanel";
                portraitCpuPanel = MakePlate(this, new Color(0.129f, 0.11f, 0.078f), new Color(0.478f, 0.341f, 0.094f));
                portraitCpuPanel.Name = "PortraitCpuPanel";
                namePlayerBar = MakePlate(this, new Color(0.184f, 0.153f, 0.106f), new Color(0.478f, 0.341f, 0.094f));
                namePlayerBar.Name = "NamePlayerBar";
                nameCpuBar = MakePlate(this, new Color(0.184f, 0.153f, 0.106f), new Color(0.478f, 0.341f, 0.094f));
                nameCpuBar.Name = "NameCpuBar";
            }
            Place(portraitPlayerPanel, logical, 36, 40, 232, 224);
            Place(portraitCpuPanel, logical, 532, 40, 232, 224);
            Place(namePlayerBar, logical, 36, 268, 232, 34);
            Place(nameCpuBar, logical, 532, 268, 232, 34);
            //The panels are frames: the portrait is fitted inside its panel rect and clipped,
            //and the name is clipped to its bar so neither can spill over the panel edge.
            if (P1SelectedRender != null)
            {
                if (portraitPlayerClip == null)
                {
                    portraitPlayerClip = MakeClip(this, "PortraitPlayerClip");
                    P1SelectedRender.Reparent(portraitPlayerClip, false);
                }
                //The tag strip at the top of the panel belongs to the pill, so the art starts
                //under it: the label never sits on the fighter's head, whatever it says.
                Place(portraitPlayerClip, logical, 36, 62, 232, 202);
                FillHeight(P1SelectedRender, portraitPlayerClip.Size);
            }
            if (P2SelectedRender != null)
            {
                if (portraitCpuClip == null)
                {
                    portraitCpuClip = MakeClip(this, "PortraitCpuClip");
                    P2SelectedRender.Reparent(portraitCpuClip, false);
                }
                Place(portraitCpuClip, logical, 532, 62, 232, 202);
                //Both side panels show the same image: the fighter's full-body idle frame. The card
                //in the middle carries the bust and stays out of the panels.
                SetProfileRender(P2SelectedRender, fightersList.elements[P2Selected].Profile);
                P2SelectedRender.Visible = true;
                FillHeight(P2SelectedRender, portraitCpuClip.Size);
            }
            if (P1SelectedName != null)
            {
                PlaceControl(P1SelectedName, logical, 40, 276, 224, 20, MenuSkin.LabelUnits);
                P1SelectedName.ClipText = true;
                P1SelectedName.HorizontalAlignment = HorizontalAlignment.Center;
            }
            if (P2SelectedName != null)
            {
                PlaceControl(P2SelectedName, logical, 536, 276, 224, 20, MenuSkin.LabelUnits);
                P2SelectedName.ClipText = true;
                P2SelectedName.HorizontalAlignment = HorizontalAlignment.Center;
                P2SelectedName.Text = FullNameFor(P2Selected);
                P2SelectedName.Visible = true;
            }
        }

        //Stage select had no layout of its own: its nodes were fixed pixel offsets tuned for one
        //resolution, so the stage card covered both portrait panels, the thumbnail strip ran off the
        //bottom edge and the arrows sat half outside the screen. It now uses the same 800x360 grid as
        //the portrait panels: the card fills the gap between them, the name and song lines sit under
        //it, the strip is one row of equal cells inside the bottom margin, and the arrows are inset.
        private void BuildStageLayout(Vector2 logical)
        {
            if (StageSelectMode == null || !StageSelectMode.Visible) return;

            Rect2 cardRect = FitInside(StageSelectedRender, logical, 276, 40, 248, 160);
            FrameStageCard(cardRect);
            PlaceControl(StageSelectedName, logical, 276, 204, 248, 18, MenuSkin.PlateUnits);
            if (StageSelectedName != null) StageSelectedName.HorizontalAlignment = HorizontalAlignment.Center;
            //The song line only earns its bar when there is a real song name; the Auto stage
            //repeats the stage name there, which is why it read as "Auto" twice.
            //The song line stays above the strip; with an empty song list it reads as no song
            //rather than vanishing. The list itself comes from Soundtrack.tres, so adding a
            //track there is all it takes for it to appear.
            if (SongSelectedName != null)
            {
                SongSelectedName.Visible = true;
                PlaceControl(SongSelectedName, logical, 260, 204, 280, 14, MenuSkin.LabelUnits);
                SongSelectedName.HorizontalAlignment = HorizontalAlignment.Center;
                SongSelectedName.Text = CurrentSongLabel();
            }
            PlaceNamed("SongBackground", logical, 260, 202, 280, 18);

            //The name bars belong to the portraits, so on this screen they carry the two
            //fighters that were already picked instead of sitting empty.
            if (P1SelectedName != null) P1SelectedName.Text = FullNameFor(P1Selected);
            if (P2SelectedName != null) P2SelectedName.Text = FullNameFor(P2Selected);

            //The strip is one row of equal cells inside the bottom margin, lifted clear of the
            //control band underneath it so BACK, OK and the song keys never sit on a stage cell.
            //Every cell is the same size and the same shape as the art: the thumbnails are 3:2,
            //so a 16:9 cell letterboxed each one and the row read as cells of different heights.
            //One height constant for the band, the width derived from it, and the frame drawn by
            //the UI for every cell instead of living inside two of the textures.
            if (stagesContainer != null)
            {
                Place(stagesContainer, logical, 20, 224, 760, 72);
                stagesContainer.AddThemeConstantOverride("separation", (int)(4 * logical.X));
                stagesContainer.Alignment = BoxContainer.AlignmentMode.Center;
                int cellCount = Mathf.Max(1, stagesContainer.GetChildCount());
                float stripWidth = 760f * logical.X;
                float gap = 4f * logical.X;
                float cellH = 72f * logical.Y;
                float cellW = Mathf.Min(cellH * 3f / 2f, (stripWidth - gap * (cellCount - 1)) / cellCount);
                if (cellW < cellH * 3f / 2f) cellH = cellW * 2f / 3f;
                foreach (Node child in stagesContainer.GetChildren())
                {
                    if (child is not TextureRect cell) continue;
                    cell.CustomMinimumSize = new Vector2(cellW, cellH);
                    cell.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
                    cell.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                    cell.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                    cell.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                    FrameCell(cell, cellW, cellH, logical);
                }
            }

            //The engine's own arrow textures are hidden: the touch plates draw the only arrows
            //on this screen, so there are not two sets of them at two sizes.
            HideNamed("Arrow_Left");
            HideNamed("Arrow_Right");
            //The strip scrolls horizontally, so the vertical arrows only added clutter.
            HideNamed("Arrow_Up");
            HideNamed("Arrow_Down");
            //The song line has its own dark bar; the icon belongs to songs that have one.
            HideNamed("SongIcon");
            //The song icon was parented inside the strip, so hide it wherever it sits.
            foreach (Node child in StageSelectMode.GetChildren())
                if (child.Name == "HBoxContainer")
                    foreach (Node inner in child.GetChildren())
                        if (inner is Control ic && inner.Name == "TextureRect" && inner.GetChildCount() == 0)
                            ic.Visible = false;

            //The "Player 1 / Player 2 selecting" badges were full-size corner blocks; they are
            //small pills on the same grid now.
            //The "Player 1 / Player 2" blocks were full-corner slabs. The turn is shown with
            //the same small pill the portrait panels use.
            HideSelectingBadge(P1SelectingStage);
            HideSelectingBadge(P2SelectingStage);
            //Whose turn it is to pick the stage is decided by isPlayer1SelectingStage, and the
            //legacy slabs that used to say so are hidden above, so the screen gave no sign of the
            //active side at all. The marker points at the player instead of floating in the middle
            //of the screen: the active side's tag fills gold and its panel border brightens, and
            //the other side drops to a plain dim outline. Nothing is drawn over anything.
            StyleTagPill(p1Pill, isPlayer1SelectingStage);
            StyleTagPill(cpuPill, !isPlayer1SelectingStage);
            StylePanelTurn(portraitPlayerPanel, isPlayer1SelectingStage);
            StylePanelTurn(portraitCpuPanel, !isPlayer1SelectingStage);
            //The portrait pills already say which side is which, so a second pill above the
            //first only doubled it. The turn stays with the portrait pills.

            //Two bands, no overlap: portraits and the stage card on top, the strip along the
            //bottom at full width. Every panel is placed here because the strip cannot share
            //the bottom of the screen with portrait plates that reach down to it.
            Place(portraitPlayerPanel, logical, 20, 30, 200, 170);
            Place(portraitCpuPanel, logical, 580, 30, 200, 170);
            Place(namePlayerBar, logical, 20, 202, 200, 22);
            Place(nameCpuBar, logical, 580, 202, 200, 22);
            //The renders live inside clip frames made on the character screen; the frames are
            //what the stage screen has to move, or the portraits stay where character select
            //put them and hang over the stage view.
            Control p1Clip = StageSelectMode.GetNodeOrNull<Control>("../PortraitPlayerClip");
            Control p2Clip = StageSelectMode.GetNodeOrNull<Control>("../PortraitCpuClip");
            //The frame stops below the tag pill: with the fighter filling the frame, a pill inside it
            //would sit on his head. Same band the character screen uses, so the pill stays clear.
            if (p1Clip != null) { Place(p1Clip, logical, 26, 62, 188, 132); p1Clip.ClipContents = true; }
            if (p2Clip != null) { Place(p2Clip, logical, 586, 62, 188, 132); p2Clip.ClipContents = true; }
            //The art is a square with the fighter in part of it, so fitting the square to the frame
            //left the fighter at half the height it could be. FillHeight scales the pixels the
            //fighter actually occupies, which is what the character screen already does.
            FillHeight(P1SelectedRender, p1Clip != null ? p1Clip.Size : Vector2.Zero);
            FillHeight(P2SelectedRender, p2Clip != null ? p2Clip.Size : Vector2.Zero);
            //StagePortrait is the card art itself, so it is placed as the card, once.

            if (stageP1Name == null || !IsInstanceValid(stageP1Name))
                stageP1Name = MakeNameLabel(this, "StageP1Name");
            if (stageP2Name == null || !IsInstanceValid(stageP2Name))
                stageP2Name = MakeNameLabel(this, "StageP2Name");
            stageP1Name.Text = P1NameText();
            stageP2Name.Text = P2NameText();
            PlaceControl(stageP1Name, logical, 20, 205, 200, 16, MenuSkin.LabelUnits);
            PlaceControl(stageP2Name, logical, 580, 205, 200, 16, MenuSkin.LabelUnits);
            //The name has to fit the bar it sits in. It used to start flush on the bar's left edge
            //and cross the right edge by 7 units, so the type comes down until the words fit
            //inside the bar's own margin, with clipping as a backstop.
            FitLabelToWidth(stageP1Name, logical, 200 - 14);
            FitLabelToWidth(stageP2Name, logical, 200 - 14);
            //The card starts below the title, with air between them, or its top edge cuts the words.
            //It stops short of the song bar so the stage name has a clear line of its own: the
            //caption used to sit half under the bar.
            PlaceControl(StageSelectedName, logical, 260, 182, 280, 16, MenuSkin.PlateUnits);
            if (StageSelectedName != null) StageSelectedName.HorizontalAlignment = HorizontalAlignment.Center;
            PlaceNamed("Arrow_Left", logical, 226, 86, 24, 24);
            PlaceNamed("Arrow_Right", logical, 550, 86, 24, 24);
            //The gold triangles are one texture; the left one is turned to face left.
            //The gold triangle texture points up at rotation 0, so left is 3/4 turn and right a quarter.
            if (StageSelectMode.GetNodeOrNull<Control>("Arrow_Left") is Control al) al.Rotation = Mathf.Pi * 1.5f;
            if (StageSelectMode.GetNodeOrNull<Control>("Arrow_Right") is Control ar) ar.Rotation = Mathf.Pi * 0.5f;
            //Only the nodes this layout owns stay on screen; the rest were the old screen's
            //pieces (cursor triangle, up/down arrows, song icon) left floating over the new grid.
            foreach (Node child in StageSelectMode.GetChildren())
            {
                if (child is not Control ctl) continue;
                bool keep = ctl.Name == "StagePortrait" || ctl.Name == "Title" || ctl.Name == "StageName"
                    || ctl.Name == "SongName" || ctl.Name == "SongBackground" || ctl.Name == "HBoxContainer"
                    || ctl.Name == "Arrow_Left" || ctl.Name == "Arrow_Right"
;
                if (!keep) ctl.Visible = false;
            }

        }

        private Label stageP1Name, stageP2Name;

        //One place decides what the song line says, and it reads the list, never a literal.
        private string CurrentSongLabel()
        {
            if (songsList == null || songsList.elements == null || songsList.elements.Length == 0) return "No song";
            if (BGMSelected == -2) return "Auto";
            if (BGMSelected == -1) return "Random";
            if (BGMSelected >= 0 && BGMSelected < songsList.elements.Length) return songsList.elements[BGMSelected].SongName;
            return "No song";
        }

        private string P1NameText()
        {
            return FullNameFor(P1Selected);
        }

        private string P2NameText()
        {
            return FullNameFor(P2Selected);
        }

        private static Label MakeNameLabel(Control parent, string name)
        {
            Label label = new Label();
            label.Name = name;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            parent.AddChild(label);
            return label;
        }

        //Keep the art inside its panel frame at any aspect, centred and cropped, never spilling.
        private static void FillClip(TextureRect art, Control clip)
        {
            if (art == null || clip == null) return;
            art.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            art.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            art.Position = Vector2.Zero;
            art.Size = clip.Size;
        }

        private void HideNamed(string nodeName)
        {
            if (StageSelectMode == null) return;
            Control c = StageSelectMode.GetNodeOrNull<Control>(nodeName);
            if (c != null) c.Visible = false;
        }

        private void PlaceNamed(string nodeName, Vector2 logical, float x, float y, float w, float h)
        {
            if (StageSelectMode == null) return;
            Control c = StageSelectMode.GetNodeOrNull<Control>(nodeName);
            if (c != null) Place(c, logical, x, y, w, h);
        }

        private static void HideSelectingBadge(Control badge)
        {
            if (badge != null) badge.Visible = false;
        }

        private void PlaceSelectingBadge(Control badge, Vector2 logical, float x, float y)
        {
            if (badge == null) return;
            Place(badge, logical, x, y, 100, 20);
            foreach (Node child in badge.GetChildren())
                if (child is Label label) label.AddThemeFontSizeOverride("font_size", MenuSkin.Px(MenuSkin.PlateUnits));
        }

        //Fit a texture inside a grid rect without changing its aspect, centred.
        private static Rect2 FitInside(TextureRect rect, Vector2 logical, float x, float y, float w, float h)
        {
            if (rect == null) return new Rect2();
            Vector2 box = new Vector2(w * logical.X, h * logical.Y);
            rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            rect.StretchMode = TextureRect.StretchModeEnum.Scale;
            rect.Position = new Vector2(x * logical.X + gridOffsetX, y * logical.Y);
            if (rect.Texture == null) { rect.Size = box; return new Rect2(rect.Position, rect.Size); }
            Vector2 tex = rect.Texture.GetSize();
            if (tex.X <= 0f || tex.Y <= 0f) { rect.Size = box; return new Rect2(rect.Position, rect.Size); }
            float scale = Mathf.Min(box.X / tex.X, box.Y / tex.Y);
            rect.Size = tex * scale;
            rect.Position += (box - rect.Size) * 0.5f;
            return new Rect2(rect.Position, rect.Size);
        }

        private string SideTag(int player)
        {
            string seat = player == 0 ? "P1" : "P2";
            if (Match.SelectedModeSettings.NetcodeMode == NetcodeMode.ONLINE)
                return seat; //A remote seat has no local device, but is not the CPU.

            int device = player == 0 ? Match.P1SelectedDevice : Match.P2SelectedDevice;
            return device >= 0 ? seat : Match.SelectedModeSettings.NoAI ? "DUMMY" : "CPU";
        }

        //The tag lives in the clear strip at the top of its own portrait panel, above the head,
        //and it is sized from its own lettering. A Label grows to its text the moment it is given
        //some, so the font is set first and the rect is measured from that font.
        private const float PillBandY = 42;
        private const float PillBandH = 18;

        private void LayoutTurnPill(Label pill, int player, Vector2 logical)
        {
            string side = SideTag(player);
            bool choosing = SelectionMode == CharacterSelectMode.CHARACTER_SELECT &&
                player == (P1Finished ? 1 : 0);
            pill.Text = !choosing ? side :
                side == "CPU" ? "PICK CPU" :
                side == "DUMMY" ? "SET DUMMY" :
                Match.SelectedModeSettings.NetcodeMode == NetcodeMode.ONLINE ? $"PICK {side}" :
                PlayerSelection == CharacterSelectStyle.VERSUS ? $"{side} PICK" : "YOUR PICK";
            pill.ClipText = true;

            float dp = logical.X;
            int fontSize = MenuSkin.Px(choosing ? MenuSkin.LabelUnits : MenuSkin.PlateUnits);
            pill.AddThemeFontSizeOverride("font_size", fontSize);
            float room = 212 * dp;
            float measured = MenuSkin.Pixel().GetStringSize(pill.Text, fontSize: fontSize).X;
            while (measured > room && fontSize > 6)
            {
                fontSize--;
                pill.AddThemeFontSizeOverride("font_size", fontSize);
                measured = MenuSkin.Pixel().GetStringSize(pill.Text, fontSize: fontSize).X;
            }

            float width = Mathf.Clamp((measured + 14 * dp) / dp, 60, 216);
            float panelLeft = player == 0 ? 36 : 532;
            Place(pill, logical, panelLeft + (232 - width) * 0.5f, PillBandY, width, PillBandH);
        }

        //The active pill says what to pick, in addition to the existing gold portrait border.
        private void UpdateTurnMarker()
        {
            if (SelectionMode != CharacterSelectMode.CHARACTER_SELECT)
            {
                //The stage screen styles the same pills itself, so hand them back to it.
                turnMarkerState = -1;
                return;
            }

            bool p1Turn = !P1Finished;
            int state = p1Turn ? 1 : 0;
            if (state == turnMarkerState) return;
            turnMarkerState = state;

            StyleTagPill(p1Pill, p1Turn);
            StyleTagPill(cpuPill, !p1Turn);
            StylePanelTurn(portraitPlayerPanel, p1Turn);
            StylePanelTurn(portraitCpuPanel, !p1Turn);
        }

        //The turn marker, in the two states it has. Both are the same pill and the same plate the
        //screen already draws, so switching sides moves no layout and adds nothing to the screen.
        private static void StyleTagPill(Label pill, bool active)
        {
            if (pill == null) return;
            StyleBoxFlat box = new StyleBoxFlat();
            box.BgColor = active ? new Color(0.478f, 0.341f, 0.094f) : new Color(0.11f, 0.09f, 0.063f);
            box.BorderColor = active ? new Color(0.965f, 0.84f, 0.55f) : new Color(0.478f, 0.341f, 0.094f);
            box.SetBorderWidthAll(active ? 2 : 1);
            pill.AddThemeStyleboxOverride("normal", box);
            pill.AddThemeColorOverride("font_color", active ? new Color(0.10f, 0.07f, 0.03f) : new Color(0.66f, 0.56f, 0.37f));
        }

        private static void StylePanelTurn(Panel panel, bool active)
        {
            if (panel == null) return;
            StyleBoxFlat box = new StyleBoxFlat();
            box.BgColor = new Color(0.129f, 0.11f, 0.078f);
            box.BorderColor = active ? new Color(0.965f, 0.84f, 0.55f) : new Color(0.478f, 0.341f, 0.094f);
            box.SetBorderWidthAll(active ? 3 : 1);
            box.SetCornerRadiusAll(8);
            panel.AddThemeStyleboxOverride("panel", box);
        }

        private static Panel MakePlate(Control parent, Color fill, Color edge)
        {
            Panel panel = new Panel();
            panel.MouseFilter = Control.MouseFilterEnum.Ignore;
            //Behind the portrait art and the name labels, which are siblings added earlier.
            panel.ZIndex = -1;
            StyleBoxFlat box = new StyleBoxFlat();
            box.BgColor = fill;
            box.BorderColor = edge;
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(8);
            panel.AddThemeStyleboxOverride("panel", box);
            parent.AddChild(panel);
            return panel;
        }

        private static void Place(Control c, Vector2 logical, float x, float y, float w, float h)
        {
            c.Position = new Vector2(x * logical.X + gridOffsetX, y * logical.Y);
            c.Size = new Vector2(w, h) * logical;
        }

        //Shrinks a label's font until its text fits the width it has, in grid units, and clips the
        //rest. The same measured fit the character screen's pill uses.
        private static void FitLabelToWidth(Label label, Vector2 logical, float widthUnits)
        {
            if (label == null) return;
            label.ClipText = true;
            float dp = logical.X;
            int fontSize = MenuSkin.Px(MenuSkin.LabelUnits);
            label.AddThemeFontSizeOverride("font_size", fontSize);
            float room = widthUnits * dp;
            float measured = MenuSkin.Pixel().GetStringSize(label.Text, fontSize: fontSize).X;
            while (measured > room && fontSize > 6)
            {
                fontSize--;
                label.AddThemeFontSizeOverride("font_size", fontSize);
                measured = MenuSkin.Pixel().GetStringSize(label.Text, fontSize: fontSize).X;
            }
        }

        private static void PlaceControl(Control c, Vector2 logical, float x, float y, float w, float h, float fontSize)
        {
            Place(c, logical, x, y, w, h);
            if (c is Label label) label.AddThemeFontSizeOverride("font_size", MenuSkin.Px(fontSize));
        }

        private static Control MakeClip(Control parent, string name)
        {
            Control clip = new Control();
            clip.Name = name;
            clip.MouseFilter = Control.MouseFilterEnum.Ignore;
            clip.ClipContents = true;
            parent.AddChild(clip);
            return clip;
        }

        //The art texture carries transparent margins (guard.png is 384x384 with the fighter
        //in a 152x244 box), so fitting the whole texture inside the panel leaves the figure
        //small in the middle of it. Scale on the used pixels instead: the fighter's height
        //becomes the panel's height, the width follows, and the clip container cuts whatever
        //spills past the panel edge.
        private static void FillHeight(TextureRect render, Vector2 panelSize)
        {
            if (render == null || render.Texture == null) return;
            Vector2 texSize = render.Texture.GetSize();
            Rect2 used = UsedRect(render.Texture);
            if (texSize.X <= 0f || texSize.Y <= 0f || used.Size.X <= 0f || used.Size.Y <= 0f) return;

            float scale = panelSize.Y / used.Size.Y;
            render.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            render.StretchMode = TextureRect.StretchModeEnum.Scale;
            render.Size = texSize * scale;
            render.Position = new Vector2(
                (panelSize.X - used.Size.X * scale) * 0.5f - used.Position.X * scale,
                -used.Position.Y * scale);
        }

        private static Rect2 UsedRect(Texture2D texture)
        {
            ulong key = texture.GetInstanceId();
            if (usedRectCache.TryGetValue(key, out Rect2 cached)) return cached;

            Rect2 used = new Rect2(Vector2.Zero, texture.GetSize());
            Image image = texture.GetImage();
            if (image != null)
            {
                Rect2I u = image.GetUsedRect();
                if (u.Size.X > 0 && u.Size.Y > 0) used = new Rect2(u.Position, u.Size);
            }
            usedRectCache[key] = used;
            return used;
        }

        private void UpdateFightButton()
        {
            if (charactersContainer == null) return;
            if (fightButton == null)
            {
                fightButton = new Button();
                fightButton.Name = "FightButton";
                fightButton.Text = "FIGHT";
                fightButton.AddThemeFontSizeOverride("font_size", MenuSkin.Px(MenuSkin.PlateUnits));
                StyleBoxFlat gold = new StyleBoxFlat();
                gold.BgColor = new Color(0.788f, 0.588f, 0.184f);
                gold.BorderColor = new Color(0.980f, 0.878f, 0.596f);
                gold.SetBorderWidthAll(1);
                gold.SetCornerRadiusAll(8);
                fightButton.AddThemeStyleboxOverride("normal", gold);
                StyleBoxFlat goldHover = (StyleBoxFlat)gold.Duplicate();
                goldHover.BgColor = new Color(0.878f, 0.678f, 0.274f);
                fightButton.AddThemeStyleboxOverride("hover", goldHover);
                fightButton.AddThemeStyleboxOverride("pressed", goldHover);
                fightButton.AddThemeColorOverride("font_color", new Color(0.10f, 0.07f, 0.03f));
                fightButton.AddThemeColorOverride("font_hover_color", new Color(0.10f, 0.07f, 0.03f));
                fightButton.Pressed += () => fightPressed = true;
                (charactersContainer.GetParent() as Control)?.AddChild(fightButton);
            }
            const float w = 120f, h = 44f;
            fightButton.Size = new Vector2(w, h);
            fightButton.Position = charactersContainer.Position + new Vector2(
                (charactersContainer.Size.X - w) / 2f,
                charactersContainer.Size.Y + 46f);
        }

        private void SelectCharacterP1()
        {
            if (P1Up)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P1Selected -= charactersContainer.Columns;
                if (P1Selected < 0) P1Selected += charactersContainer.Columns;
            }
            if (P1Down)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P1Selected += charactersContainer.Columns;
                if (P1Selected >= fightersList.elements.Length) 
                    P1Selected -= charactersContainer.Columns;
            }
            if (P1Left)
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (P1Selected % charactersContainer.Columns > 0)
                    P1Selected--;
            }
            if (P1Right)
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (P1Selected % charactersContainer.Columns < charactersContainer.Columns - 1)
                    P1Selected++;
                if (P1Selected >= fightersList.elements.Length)
                    P1Selected = fightersList.elements.Length - 1;
            }
            if (P1Confirm)
            {
                AudioManager.Instance.PlayMenuClip(1);
                if (P1Selected >= fightersList.elements.Length)
                    P1Selected = fightersList.elements.Length - 1;
                
                P1State = CharacterSelectState.SELECTING_COLOR;
                CallColorSelectP1();
                AudioManager.Instance.PlayAnnouncerClip(7 + P1Selected);
            }
            if (P1Return)
            {
                ReturnToPrevious();   
            }
            if (P1Options)
            {
                CallInputRemapperP1();
            }
        }

        private void CallColorSelectP1()
        {
            //The colour picker is off. P1 is pinned to the first palette and MatchSetup hands the
            //other palette to the CPU when both sides picked the same one, so the character select
            //goes straight from the character to FIGHT. ColorSelectMenu is left intact.
            P1ColorSelected = 0;
            P1State = CharacterSelectState.DONE;
            if (SinglePlayerSelection) P2State = CharacterSelectState.DONE;
        }

        private void SelectColorP1()
        {
            if (P1Up)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P1ColorSelected--;
                if (P1ColorSelected < 0) P1ColorSelected = 0;
                P1ColorSelect.SelectElement(P1ColorSelected);
            }
            if (P1Down)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P1ColorSelected++;
                if (P1ColorSelected >= fightersList.elements[P1Selected].ColorPalettes.Length)
                    P1ColorSelected = fightersList.elements[P1Selected].ColorPalettes.Length - 1;
                P1ColorSelect.SelectElement(P1ColorSelected);
            }
            if (P1Confirm)
            {
                AudioManager.Instance.PlayMenuClip(3);
                if (!P2Finished) isPlayer1SelectingStage = true;
                P1State = CharacterSelectState.DONE;
                if (SinglePlayerSelection) P2State = CharacterSelectState.DONE;
                P1ColorSelect.Deactivate();
            }
            if (P1Return)
            {
                AudioManager.Instance.PlayMenuClip(2);
                P1State = CharacterSelectState.SELECTING_CHARACTER;
                P1ColorSelect.Deactivate();
            }
        }

        private void CallInputRemapperP1()
        {
            Remapper.ToggleInputMapperP1(Match.P1SelectedDevice);
            P1State = CharacterSelectState.REMAPPING_INPUTS;
        }

        private void HideInputRemapperP1()
        {
            P1State = CharacterSelectState.SELECTING_CHARACTER;
        }

        private void SelectCharacterP2()
        {
            //The active pill and the touch arrows start on P1 in every mode.
            //Do not let a second device confirm invisibly before that turn is done.
            if (!P1Finished) return;
            if (P2Up)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P2Selected -= charactersContainer.Columns;
                if (P2Selected < 0) P2Selected += charactersContainer.Columns;
            }
            if (P2Down)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P2Selected += charactersContainer.Columns;
                if (P2Selected >= fightersList.elements.Length)
                    P2Selected -= charactersContainer.Columns;
            }
            if (P2Left)
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (P2Selected % charactersContainer.Columns > 0)
                    P2Selected--;
            }
            if (P2Right)
            {
                AudioManager.Instance.PlayMenuClip(0);
                if (P2Selected % charactersContainer.Columns < charactersContainer.Columns - 1)
                    P2Selected++;
                if (P2Selected >= fightersList.elements.Length)
                    P2Selected = fightersList.elements.Length - 1;
            }
            if (P2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(1);
                if (P2Selected >= fightersList.elements.Length)
                    P2Selected = fightersList.elements.Length - 1;

                P2State = CharacterSelectState.SELECTING_COLOR;
                AudioManager.Instance.PlayAnnouncerClip(7 + P2Selected);
                CallColorSelectP2();
            }
            if (P2Return)
            {
                AudioManager.Instance.PlayMenuClip(2);
                ReturnToPrevious();
            }
            if (P2Options)
            {
                CallInputRemapperP2();
            }
        }

        private void CallColorSelectP2()
        {
            //Same as P1: no colour step. MatchSetup gives the second side the other palette.
            P2ColorSelected = 0;
            P2State = CharacterSelectState.DONE;
        }

        private void SelectColorP2()
        {
            if (P2Up)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P2ColorSelected--;
                if (P2ColorSelected < 0) P2ColorSelected = 0;
                P2ColorSelect.SelectElement(P2ColorSelected);
            }
            if (P2Down)
            {
                AudioManager.Instance.PlayMenuClip(0);
                P2ColorSelected++;
                if (P2ColorSelected >= fightersList.elements[P2Selected].ColorPalettes.Length)
                    P2ColorSelected = fightersList.elements[P2Selected].ColorPalettes.Length - 1;
                P2ColorSelect.SelectElement(P2ColorSelected);
            }
            if (P2Confirm)
            {
                AudioManager.Instance.PlayMenuClip(3);
                if (!P1Finished) isPlayer1SelectingStage = false;
                P2State = CharacterSelectState.DONE;
                P2ColorSelect.Deactivate();
            }
            if (P2Return)
            {
                AudioManager.Instance.PlayMenuClip(2);
                P2State = CharacterSelectState.SELECTING_CHARACTER;
                P2ColorSelect.Deactivate();
            }
        }

        private void CallInputRemapperP2()
        {
            Remapper.ToggleInputMapperP2(Match.P2SelectedDevice);
            P2State = CharacterSelectState.REMAPPING_INPUTS;
        }

        private void HideInputRemapperP2()
        {
            P2State = CharacterSelectState.SELECTING_CHARACTER;
        }

        //Android back on the select screens takes the same step as the
        //players' return input: colour back to character, stage back to character,
        //character back to the menu.
        public override void _Notification(int what)
        {
            base._Notification(what);
            if ((long)what != NotificationWMGoBackRequest) return;
            if (!Visible) return;
            ReturnToPrevious();
        }

        private void ReturnToPrevious()
        {
            if (PlayerSelection > 0 && P1Finished)
            {
                P1State = CharacterSelectState.SELECTING_CHARACTER;
                P2State = CharacterSelectState.SELECTING_CHARACTER;
                return;
            }
            if (returnTo == "")
            {
                Visible = false;
                return;
            }

            LoadingScreenManager.Instance.LoadScene(returnTo);
        }

        private void SelectStage()
        {
            if (!AllowSelectStage) { MatchSetup(); return; }
            bool Up, Down, Left, Right, Confirm, Return;
            if (isPlayer1SelectingStage)
            {
                Up = P1Up;
                Down = P1Down;
                Left = P1Left;
                Right = P1Right;
                Confirm = P1Confirm;
                Return = P1Return;
            }
            else
            {
                Up = P2Up;
                Down = P2Down;
                Left = P2Left;
                Right = P2Right;
                Confirm = P2Confirm;
                Return = P2Return;
            }
                
            if (Left)
            {
                AudioManager.Instance.PlayMenuClip(0);
                StageSelected--;
                if (StageSelected < -2) StageSelected = -2;
            }
            if (Right)
            {
                AudioManager.Instance.PlayMenuClip(0);
                StageSelected++;
                if (StageSelected >= stagesList.elements.Length) 
                    StageSelected = stagesList.elements.Length - 1;
            }
            if (Up)
            {
                AudioManager.Instance.PlayMenuClip(0);
                BGMSelected--;
                if (BGMSelected < -2) BGMSelected = -2;
            }
            if (Down)
            {
                AudioManager.Instance.PlayMenuClip(0);
                BGMSelected++;
                if (BGMSelected >= songsList.elements.Length) 
                    BGMSelected = songsList.elements.Length - 1;
            }
            if (Confirm)
            {
                if (StageSelected == -2)
                    StageSelected = fightersList.elements[P2Selected].Profile.AutoStage;
                else if (StageSelected == -1)
                    StageSelected = randomSelection.Next(0, stagesList.elements.Length);
                
                //No song list means nothing to pick: stay on "none" instead of indexing an empty array
                if (songsList == null || songsList.elements == null || songsList.elements.Length == 0)
                    BGMSelected = -2;
                else if (BGMSelected == -2)
                    BGMSelected = fightersList.elements[P2Selected].Profile.AutoBGM;
                else if (BGMSelected == -1)
                    BGMSelected = randomSelection.Next(0, songsList.elements.Length);
                if (songsList == null || songsList.elements == null || songsList.elements.Length == 0 || BGMSelected >= songsList.elements.Length)
                    BGMSelected = -2;
                
                AllSet = true;
                MatchSetup();
            }
            if (Return)
            {
                AudioManager.Instance.PlayMenuClip(2);
                P1State = CharacterSelectState.SELECTING_CHARACTER;
                P2State = CharacterSelectState.SELECTING_CHARACTER;
            }
        }

        //Placeholder art (the engine capsule) would be blown up far past its own pixels
        private static void SetProfileRender(TextureRect panel, FighterProfile profile)
        {
            if (panel == null) return;
            Texture2D art = profile != null && profile.SelectRender != null ? profile.SelectRender : profile.Render;
            if (profile == null || profile.PlaceholderArt || art == null) { panel.Texture = null; return; }

            panel.Texture = art;
        }

        private static Label MakeCardLabel(Control card, string text)
        {
            Label label = new Label();
            label.Name = "CardName";
            label.Text = text;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            MenuSkin.PlateText(label, new Color(0.89f, 0.78f, 0.56f));
            label.AddThemeColorOverride("font_color", new Color(0.89f, 0.78f, 0.56f));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.Position = new Vector2(0, CardSide + 2);
            label.Size = new Vector2(CardSide, 14);
            card.AddChild(label);
            return label;
        }

        private Label MakePill(Control anchor, string text, bool player)
        {
            Label pill = new Label();
            pill.Name = "TagPill";
            pill.Text = text;
            pill.MouseFilter = Control.MouseFilterEnum.Ignore;
            //The portrait art is drawn inside a clip frame that is a later sibling, so the pill
            //has to sit above it or a portrait with no transparent margin swallows the pill.
            pill.ZIndex = 2;
            MenuSkin.PlateText(pill, player ? new Color(0.10f, 0.07f, 0.03f) : new Color(0.66f, 0.56f, 0.37f));
            pill.HorizontalAlignment = HorizontalAlignment.Center;
            pill.VerticalAlignment = VerticalAlignment.Center;
            Color fill = player ? new Color(0.478f, 0.341f, 0.094f) : new Color(0.11f, 0.09f, 0.063f);
            Color edge = player ? new Color(0.965f, 0.84f, 0.55f) : new Color(0.478f, 0.341f, 0.094f);
            StyleBoxFlat box = new StyleBoxFlat();
            box.BgColor = fill;
            box.BorderColor = edge;
            box.SetBorderWidthAll(1);
            pill.AddThemeStyleboxOverride("normal", box);
            pill.AddThemeColorOverride("font_color", player ? new Color(0.10f, 0.07f, 0.03f) : new Color(0.66f, 0.56f, 0.37f));
            pill.Position = new Vector2(8, 6);
            pill.Size = new Vector2(40, 16);
            anchor.AddChild(pill);
            return pill;
        }

        //A gold border around the selected card. The design fills the card gold, but
        //the card art covers anything behind it and a gold tint over the art reads
        //muddy at this size, so the selection is drawn as a frame instead.
        private static Control MakeSelectionMark(Control card)
        {
            Control mark = new Control();
            mark.Name = "SelectionMark";
            mark.MouseFilter = Control.MouseFilterEnum.Ignore;
            foreach (string side in new[] { "Top", "Bottom", "Left", "Right" })
            {
                ColorRect bar = new ColorRect();
                bar.Name = side;
                bar.Color = new Color(1f, 0.78f, 0.12f);
                bar.MouseFilter = Control.MouseFilterEnum.Ignore;
                mark.AddChild(bar);
            }
            mark.Visible = false;
            card.AddChild(mark);
            return mark;
        }

        private static readonly Color P1SelectionColor = new Color(1f, 0.78f, 0.12f);
        private static readonly Color P2SelectionColor = new Color(0.35f, 0.8f, 1f);

        private static void SetSelectionColor(Control mark, Color color)
        {
            foreach (string side in new[] { "Top", "Bottom", "Left", "Right" })
                mark.GetNode<ColorRect>(side).Color = color;
        }

        private static void LayoutSelectionMark(Control mark)
        {
            const float t = 4f;
            Vector2 size = mark.Size;
            mark.GetNode<ColorRect>("Top").Position = Vector2.Zero;
            mark.GetNode<ColorRect>("Top").Size = new Vector2(size.X, t);
            mark.GetNode<ColorRect>("Bottom").Position = new Vector2(0, size.Y - t);
            mark.GetNode<ColorRect>("Bottom").Size = new Vector2(size.X, t);
            mark.GetNode<ColorRect>("Left").Position = new Vector2(0, t);
            mark.GetNode<ColorRect>("Left").Size = new Vector2(t, Mathf.Max(0, size.Y - t * 2));
            mark.GetNode<ColorRect>("Right").Position = new Vector2(size.X - t, t);
            mark.GetNode<ColorRect>("Right").Size = new Vector2(t, Mathf.Max(0, size.Y - t * 2));
        }

        //Both name bars carry the fighter's full name on every screen; the card caption keeps the
        //short name. The P2 bar used to be overwritten with the card caption, so the two sides
        //disagreed on the same screen.
        private string FullNameFor(int index)
        {
            if (fightersList == null || fightersList.elements == null || index < 0 || index >= fightersList.elements.Length) return "Random";
            FighterProfile profile = fightersList.elements[index].Profile;
            if (profile == null) return "Random";
            return string.IsNullOrEmpty(profile.FighterName) ? profile.ShortName : profile.FighterName;
        }

        private void UpdateMenuVisuals()
        {
            bool canShowP2 = SinglePlayerSelection || (PlayerSelection > 0 && !P1Finished);
            P2SelectedRender.Visible = !canShowP2;
            P2SelectedName.Visible = !canShowP2;
            //The legacy P2 tag was a 128x128 texture with a red plate baked into it. It is not a
            //plate like the others and it cannot be made into one, so it stays off the card and
            //the pill beside the portrait says which side is which instead.
            P2Cursor.Visible = false;

            if (P1Selected < fightersList.elements.Length)
            {
                SetProfileRender(P1SelectedRender, fightersList.elements[P1Selected].Profile);
                P1SelectedName.Text = fightersList.elements[P1Selected].Profile.FighterName;
            }
            else
            {
                //No portrait art for the random slot: leave the panel empty rather than a blank slab
                P1SelectedRender.Texture = null;
                P1SelectedName.Text = "Random";
            }
            if (P2Selected < fightersList.elements.Length)
            {
                SetProfileRender(P2SelectedRender, fightersList.elements[P2Selected].Profile);
                P2SelectedName.Text = fightersList.elements[P2Selected].Profile.FighterName;
            }
            else
            {
                P2SelectedRender.Texture = null;
                P2SelectedName.Text = "Random";
            }

            P1SelectingStage.Visible = isPlayer1SelectingStage;
            P2SelectingStage.Visible = !isPlayer1SelectingStage;

            StageCursor.GlobalPosition = stageButtons[StageSelected + 2].GlobalPosition;

            if (SelectionMode == CharacterSelectMode.STAGE_SELECT)
            {
                if (StageSelected == -2)//Auto
                {
                    StageSelectedRender.Texture = autoStageThumbnail;
                    StageSelectedName.Text = "Auto";
                }
                else if (StageSelected == -1)//Random
                {
                    StageSelectedRender.Texture = randomStageThumbnail;
                    StageSelectedName.Text = "Random";
                }
                else if (StageSelected >= 0)
                {
                    StageSelectedRender.Texture = stagesList.elements[StageSelected].Thumbnail;
                    StageSelectedName.Text = stagesList.elements[StageSelected].Name;
                }
            }
            else
            {
                StageSelectedRender.Texture = null;
            }
            
            SongSelectedName.Text = CurrentSongLabel();
        }

        void MatchSetup()
        {
            //Nothing above can leave a side off the roster now that the RANDOM card is gone, but
            //the indices below index the roster directly, so clamp them rather than trust that.
            if (P1Selected >= fightersList.elements.Length) P1Selected = fightersList.elements.Length - 1;
            if (P2Selected >= fightersList.elements.Length) P2Selected = fightersList.elements.Length - 1;

            if (P2Selected == P1Selected && P2ColorSelected == P1ColorSelected)
                P2ColorSelected++;
            if (P2ColorSelected >= fightersList.elements[P2Selected].ColorPalettes.Length)
                P2ColorSelected = 0;

            Match.P1SelectedCharacter = fightersList.elements[P1Selected].ColorPalettes[P1ColorSelected].Instance;
            Match.P2SelectedCharacter = fightersList.elements[P2Selected].ColorPalettes[P2ColorSelected].Instance;
            Match.SelectedStage = stagesList.elements[StageSelected].Instance;
            Match.SelectedBGM = BGMSelected >= 0 && BGMSelected < songsList.elements.Length ? songsList.elements[BGMSelected].clip : null;

            if (destination == null)
            {
                Visible = false;
                return;
            }
            LoadingScreenManager.Instance.LoadMatch(destination, fightersList.elements[P1Selected].Profile, fightersList.elements[P2Selected].Profile);
        }

        //Every strip cell gets the same frame, drawn here rather than baked into the art. AUTO and
        //the question mark carried a white border inside their PNGs while the stage thumbnails
        //carried none, which is why the row read as uneven heights even at one cell size.
        private static void FrameCell(TextureRect cell, float w, float h, Vector2 logical)
        {
            Panel frame = cell.GetNodeOrNull<Panel>("CellFrame");
            if (frame == null)
            {
                frame = new Panel();
                frame.Name = "CellFrame";
                frame.MouseFilter = Control.MouseFilterEnum.Ignore;
                StyleBoxFlat box = new StyleBoxFlat();
                box.BgColor = new Color(0, 0, 0, 0);
                box.BorderColor = new Color(0.478f, 0.341f, 0.094f);
                box.SetBorderWidthAll(2);
                box.SetCornerRadiusAll(0);
                frame.AddThemeStyleboxOverride("panel", box);
                cell.AddChild(frame);
            }
            frame.Position = Vector2.Zero;
            frame.Size = new Vector2(w, h);
        }

        //The colour lists were drawn underneath the portrait art, so the selected swatch's gold
        //fill leaked out from behind the P2 panel as a stray block running into the right edge.
        //They now sit inside their own panel above the art, sized from the panel rect, so nothing
        //is covered and nothing runs off the screen. Whether the list is shown at all is a
        //separate design question, so this never touches Visible.
        private void BuildColorListLayout(Vector2 logical)
        {
            PlaceColorList(P1ColorSelect, logical, 36, 196, 232, 66);
            PlaceColorList(P2ColorSelect, logical, 532, 196, 232, 66);
        }

        private void PlaceColorList(ColorSelectMenu list, Vector2 logical, float x, float y, float w, float h)
        {
            if (list == null) return;
            list.ZIndex = 1;
            Place(list, logical, x, y, w, h);
            //A plate behind the rows so the list reads as one control over the portrait art
            //instead of a gold block floating on it.
            Panel plate = list.GetNodeOrNull<Panel>("ColorListPlate");
            if (plate == null)
            {
                plate = new Panel();
                plate.Name = "ColorListPlate";
                plate.MouseFilter = Control.MouseFilterEnum.Ignore;
                StyleBoxFlat box = new StyleBoxFlat();
                box.BgColor = new Color(0.043f, 0.039f, 0.031f, 0.92f);
                box.BorderColor = new Color(0.478f, 0.341f, 0.094f);
                box.SetBorderWidthAll(1);
                box.SetCornerRadiusAll(0);
                plate.AddThemeStyleboxOverride("panel", box);
                list.AddChild(plate);
                list.MoveChild(plate, 0);
            }
            //An empty list draws no plate, so a player who is not picking a colour shows nothing.
            plate.Visible = list.HasRows;
            plate.Position = Vector2.Zero;
            plate.Size = new Vector2(w, h) * logical;
            if (list.GetNodeOrNull<Control>("ScrollContainer") is ScrollContainer scroll)
            {
                scroll.Position = Vector2.Zero;
                scroll.Size = new Vector2(w, h) * logical;
                scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
                scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Auto;
            }
            list.FitRows(new Vector2(w * logical.X, 30f * logical.Y), (int)(9f * logical.Y));
        }

        //"Character Select" and "Stage Select" are labels authored in the scene, so they were the
        //only screen titles still in Godot's default font at whatever size the scene carried.
        private bool titlesSkinned;

        private void SkinTitles()
        {
            if (titlesSkinned) return;
            titlesSkinned = true;
            //The scene's title rect was cut for the old font, so the title is placed on the grid
            //like every other element and its band is tall enough for the type it now carries.
            float dp = UiScale.Dp;
            float ox = UiScale.OffsetX;
            foreach (Node node in FindChildren("Title", "Label", true, false))
            {
                if (node is not Label title) continue;
                MenuSkin.TitleText(title, MenuSkin.Cream);
                title.HorizontalAlignment = HorizontalAlignment.Center;
                title.VerticalAlignment = VerticalAlignment.Center;
                title.Position = new Vector2(ox, 6 * dp);
                title.Size = new Vector2(800 * dp, 26 * dp);
            }
        }

        //The stage card is framed by the UI like the strip cells, so the frame never comes from
        //inside a texture and the card and the strip cannot disagree.
        private Panel stageCardFrame;

        private void FrameStageCard(Rect2 cardRect)
        {
            if (stageCardFrame == null)
            {
                stageCardFrame = new Panel();
                stageCardFrame.Name = "StageCardFrame";
                stageCardFrame.MouseFilter = Control.MouseFilterEnum.Ignore;
                StyleBoxFlat box = new StyleBoxFlat();
                box.BgColor = new Color(0, 0, 0, 0);
                box.BorderColor = new Color(0.478f, 0.341f, 0.094f);
                box.SetBorderWidthAll(2);
                box.SetCornerRadiusAll(0);
                stageCardFrame.AddThemeStyleboxOverride("panel", box);
                AddChild(stageCardFrame);
            }
            //The frame takes the rect the art was just fitted into, in the same call,
            //so it cannot lag a layout behind the art. It used to read the art's Size,
            //which the layout updates later in the frame, so the border framed the
            //previous rect and the card sat off-centre inside it.
            if (cardRect.Size.X > 0f && cardRect.Size.Y > 0f)
            {
                stageCardFrame.Position = cardRect.Position;
                stageCardFrame.Size = cardRect.Size;
            }
        }
    }
}
