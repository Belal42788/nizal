using Godot;
using PleaseResync;
using SakugaEngine.Resources;
using SakugaEngine.Collision;
using SakugaEngine.UI;
using System.Text;
using System.Collections.Generic;
using SakugaEngine.Global;
using MessagePack;
using SakugaEngine.GameState;
using System;

namespace SakugaEngine.Game
{
    public partial class GameManager : Node, IGameState
    {
        public static GameManager Instance;
        public InputManager[] Inputs = [];
        [Export] public MatchSettings Match;
        [Export] public GameMonitor Monitor;
        [Export] public HitNotificationList notifications;
        [Export] private CanvasLayer FighterUI;
        [Export] public FighterCamera Camera;
        private Label SeedViewer;
        private FadeScreen Curtain;
        public uint InputSize;

        public List<SakugaNode> Nodes = new List<SakugaNode>();
        private SakugaActor[] Fighters;
        private PhysicsWorld World;
        
        private HealthHUD healthHUD;
        private MetersHUD metersHUD;

        public int Frame = 0;

        //Random Number Generator
        private int generatedSeed = 0;
        private int finalSeed = 0;
        public bool ShowHitboxes;

        public Vector3I randomTest = new Vector3I();

        private GameManagerState State;
        private PauseMenu PauseScreen;
        private Control netcodeHUD;
        private Control netStatusBar;
        private Control disconnectOverlay;

        public HitNotifications[] Notifs;

        private bool paused;
        public ushort superFlashTimer;

        public bool IsSuperFlashing => superFlashTimer > 0;
        public void SetSuperFlash(ushort duration) => superFlashTimer = duration;
        
        public override void _Ready()
        {
            Instance = this;
            healthHUD = (HealthHUD)FighterUI.GetNode("GameHUD_Background");
            metersHUD = (MetersHUD)FighterUI.GetNode("GameHUD_Foreground");
            //The super exists, is wired and has a cost, so its meter is part of the match. It used
            //to be hidden on the claim that this game had no super move.
            metersHUD.GetNode<Control>("Meters").Visible = true;
            //A fresh match never starts with the debug hitbox view on.
            ShowHitboxes = false;
            SeedViewer = (Label)FighterUI.GetNode("Seed");
            Control OnlinePlayersInfo = (Control)healthHUD.GetNode("OnlineInfo");
            Control TrainingInfo = (Control)metersHUD.GetNode("TrainingInfo");
            Control InputHistory = (Control)metersHUD.GetNode("InputHistory");
            Control DebugWindow = (Control)FighterUI.GetNode("Debug");
            netcodeHUD = (Control)FighterUI.GetNode("PleaseResync_UI");

            PauseScreen = (PauseMenu)FighterUI.GetNode("PauseMenu");
            if (Monitor != null)
            {
                Monitor.Cards = (MatchCardsController)FighterUI.GetNode("MatchCards");
                Monitor.ResultsScreen = (Control)FighterUI.GetNode("ResultsScreen");
                Monitor.ResultsScreen.Visible = false;
            }
            Curtain = (FadeScreen)FighterUI.GetNode("FadeScreen");
            OnlinePlayersInfo.Visible = Match.SelectedModeSettings.ShowOnlineInfo;
            TrainingInfo.Visible = Match.SelectedModeSettings.ShowTrainingInfo;
            InputHistory.Visible = Match.SelectedModeSettings.AllowShowInputs;
            DebugWindow.Visible = Match.SelectedModeSettings.AllowShowDebugElements;
            //The network status (syncing, waiting for selections, connection lost)
            //must be visible in an online match even though the debug LAN HUD is
            //off there: hidden, a dropped connection read as a frozen game.
            //UpdateNetStatus shows it only while the network needs attention.
            netcodeHUD.Visible = Match.SelectedModeSettings.UseLAN || OnlineMatch;
            //Only the status bar is player-facing. The same scene carries the
            //debug connection panel (IP fields, buttons), which stays hidden
            //outside the debug LAN mode instead of covering the match.
            netStatusBar = netcodeHUD.GetNodeOrNull<Control>("Connection_Status");
            foreach (string panel in new[] { "Connection_Panel", "Connected_Panel" })
            {
                Control debugPanel = netcodeHUD.GetNodeOrNull<Control>(panel);
                if (debugPanel != null)
                    debugPanel.Visible = Match.SelectedModeSettings.UseLAN;
            }
            Label simInfo = netcodeHUD.GetNodeOrNull<Label>("Connection_Status/Simulation_Info");
            if (simInfo != null)
            {
                //The scene drew it for a frame counter; waiting and failure
                //sentences need the width of the bar.
                simInfo.OffsetRight = 940;
                simInfo.ClipText = false;
            }
            SeedViewer.Visible = Match.SelectedModeSettings.AllowShowDebugElements;

            if (true)
            {
                touchControls = new TouchControls(Match);
                FighterUI.AddChild(touchControls);
                FighterUI.AddChild(new TouchButtons(PauseButtons));
                FighterUI.AddChild(new TouchButtons(ResultButtons));
            }

            if (Match.SelectedModeSettings.ShowOnlineInfo && OnlinePlayersInfo != null)
            {
                ((OnlineInfo)OnlinePlayersInfo).Set(Match);
            }

            //The results and pause layouts are built for the screen they were drawn on, so a
            //rotation or a window resize has to rebuild them. The window is the thing that
            //changes size: the match renders into a SubViewport, whose own size does not follow
            //the window, so hooking that viewport never fired. With stretch aspect "expand" the
            //layout space does change when the aspect changes (wider phone, rotation, split
            //screen); it only stays put across same-aspect sizes.
            GetTree().Root.SizeChanged += OnViewportResized;
        }

        public override void _ExitTree()
        {
            if (GetTree() != null && GetTree().Root != null) GetTree().Root.SizeChanged -= OnViewportResized;
            base._ExitTree();
        }

        private void OnViewportResized()
        {
            if (Monitor == null) return;
            if (Monitor.MatchState == MatchState.RESULTS) LayoutResults();
            if (paused && PauseScreen != null) PauseScreen.Relayout();
        }

        public override void _Process(double delta)
        {
            base._Process(delta);
            if (Fighters == null) return;
            if (Monitor == null) return;

            if (SeedViewer.Visible) SeedViewer.Text = finalSeed.ToString();
            UpdateResultsView();
            UpdateNetStatus();
            UpdateRematchAgreement();
            if (Input.IsActionJustPressed("pause") && Match.AllowsPause && Monitor.MatchState == MatchState.ROUND_RUNNING)
            {
                CallDeferred("PauseControl", !paused);
            }
            if (Monitor.MatchState == MatchState.RESULTS)
                UpdateRematchResults();
        }

        //The results screen used to leave on any key. It now offers two choices, and a rematch is
        //not started on one player's word: both players ask for it, and nothing reloads until both
        //have. Offline there is nobody else to ask, so the single vote is the whole agreement.
        private const ulong RematchWaitMsec = 10000;

        private SakugaRollbackManager Rollback => GetNodeOrNull<SakugaRollbackManager>("../RollbackManager");
        private bool OnlineMatch => Match != null && Match.SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE;
        private bool rematchVoted;
        private bool rematchStarted;
        private ulong rematchVotedAt;
        private ulong rematchAgreedAt;
        //After both votes are in, keep resending ours a moment before reloading:
        //the other side may not have received it yet, and reloading closes the
        //socket it would arrive on.
        private const ulong RematchAgreedDelayMsec = 700;
        private Label rematchChoice;
        private Label leaveChoice;
        private Panel rematchChoicePlate;
        private Panel leaveChoicePlate;

        private void UpdateRematchResults()
        {
            if (rematchStarted) return;
            Control screen = Monitor.ResultsScreen;
            if (screen == null || !screen.Visible) return;
            //A player still mashing at the end must not skip the results unseen, so the screen
            //ignores input for the same moment the touch plates wait out.
            if (resultsShownAt == 0 || Time.GetTicksMsec() - resultsShownAt < ResultsGuardMsec) return;

            SakugaRollbackManager rollback = Rollback;
            if (rematchVoted)
            {
                //Agreement and the reload itself are UpdateRematchAgreement's job,
                //so they also run when the vote was cast off the results screen.
                if (!OnlineMatch) { StartRematch(); return; }
                //LEAVE has to work from here too: a player who has already voted is not held in
                //the wait for the other side. Leaving closes the session, so the peer sees LEFT
                //instead of holding a vote that can never resolve.
                if (Input.IsActionJustPressed("ui_cancel"))
                {
                    rematchVoted = false;
                    SetRematchChoiceText("");
                    CallDeferred("ReturnToMenu");
                    return;
                }
                if (rollback != null && rollback.PeerLeft) SetRematchChoiceText("LEFT");
                else if (Time.GetTicksMsec() - rematchVotedAt > RematchWaitMsec) SetRematchChoiceText("WAITING");
                return;
            }

            if (Input.IsActionJustPressed("ui_accept")) RequestRematch();
            else if (Input.IsActionJustPressed("ui_cancel")) CallDeferred("ReturnToMenu");
        }

        //Public so the results plates, the keyboard and the CI harness all cast
        //the same vote through the same path.
        public void RequestRematch()
        {
            if (rematchVoted || rematchStarted) return;
            rematchVoted = true;
            rematchVotedAt = Time.GetTicksMsec();
            SakugaRollbackManager rollback = Rollback;
            if (!OnlineMatch || rollback == null)
            {
                StartRematch();
                return;
            }
            rollback.VoteRematch();
            SetRematchChoiceText("WAITING");
        }

        private void UpdateRematchAgreement()
        {
            if (!rematchVoted || rematchStarted || !OnlineMatch) return;
            SakugaRollbackManager rollback = Rollback;
            if (rollback == null || !rollback.RemoteRematchVote) return;
            if (rematchAgreedAt == 0)
            {
                rematchAgreedAt = Time.GetTicksMsec();
                SetRematchChoiceText("STARTING");
                return;
            }
            if (Time.GetTicksMsec() - rematchAgreedAt >= RematchAgreedDelayMsec)
                StartRematch();
        }

        //The same match again: same destination, same fighters, same rules. Loading the scene
        //afresh is what keeps this match's socket and round state out of the next one.
        private void StartRematch()
        {
            //One reload, not one per frame: a second request while the first is still loading
            //restarts the load and the match never arrives.
            if (rematchStarted) return;
            rematchStarted = true;
            //The next match of this room gets its own transport key, so whichever
            //side reloads first cannot be accepted by the other's old socket.
            if (OnlineMatch) NetplayConfig.MatchEpoch++;
            string destination = GetTree().CurrentScene != null ? GetTree().CurrentScene.SceneFilePath : "";
            if (string.IsNullOrEmpty(destination)) { ReturnToMenu(); return; }

            FighterProfile p1 = Fighters != null && Fighters.Length > 0 && Fighters[0] != null ? Fighters[0].Data.Profile : null;
            FighterProfile p2 = Fighters != null && Fighters.Length > 1 && Fighters[1] != null ? Fighters[1].Data.Profile : null;
            if (p1 == null || p2 == null)
            {
                LoadingScreenManager.Instance.LoadScene(destination);
                return;
            }
            LoadingScreenManager.Instance.LoadMatch(destination, p1, p2);
        }

        private void SetRematchChoiceText(string text)
        {
            if (rematchChoice == null || !IsInstanceValid(rematchChoice)) return;
            if (rematchChoice.Text == text) return;
            rematchChoice.Text = text;
        }

        //The results screen used to be fixed pixel offsets drawn over a live match, which is why
        //the winner appeared three times and the banner sat on the name bars. The match is hidden
        //while it is up, and the overlay is laid out on the same 800x360 grid as the menus.
        private bool resultsUp;

        private void UpdateResultsView()
        {
            //A rollback can put the match back before the results screen. The screen and the touch
            //controls were only ever set on the way into RESULTS, so they have to be made to follow
            //the state back out as well, or the results stay up over a live match.
            if (Monitor.ResultsScreen != null && Monitor.ResultsScreen.Visible && Monitor.MatchState != MatchState.RESULTS)
                Monitor.ResultsScreen.Visible = false;
            //Pause and the results cannot both own the screen. The pause menu is closed and the
            //pause cleared whenever the match is not in a live round, so no ordering of pause,
            //round end and results can leave the plate sitting on top of the results.
            if (paused && Monitor.MatchState != MatchState.ROUND_RUNNING)
            {
                paused = false;
                if (PauseScreen != null) PauseScreen.CallPauseMenu(false);
            }

            //One visibility path for the overlay: it is hidden over the results and while the match
            //is paused, and shown again the moment neither applies.
            if (touchControls != null)
                touchControls.Visible = Monitor.MatchState != MatchState.RESULTS && !paused;

            bool up = Monitor.ResultsScreen != null && Monitor.ResultsScreen.Visible;
            if (up == resultsUp) return;
            resultsUp = up;
            //The moment the results appear, so the same guard covers a keyboard and a tap.
            if (up) resultsShownAt = Time.GetTicksMsec();

            if (healthHUD != null) healthHUD.Visible = !up;
            if (metersHUD != null) metersHUD.Visible = !up;
            if (Fighters != null)
            {
                foreach (SakugaActor fighter in Fighters)
                {
                    Node3D graphics = fighter != null ? fighter.GetNodeOrNull<Node3D>("Graphics") : null;
                    if (graphics != null) graphics.Visible = !up;
                }
            }
            if (up) LayoutResults();
        }

        private void LayoutResults()
        {
            Control screen = Monitor.ResultsScreen;
            if (screen == null) return;

            float scale = UiScale.Dp;
            float offsetX = UiScale.OffsetX;

            Rect2 Grid(float x, float y, float w, float h) =>
                new Rect2(offsetX + x * scale, y * scale, w * scale, h * scale);

            //Near-opaque, so the stage behind reads as a backdrop and not as a second scene.
            ColorRect scrim = screen.GetNodeOrNull<ColorRect>("ColorRect");
            if (scrim != null) scrim.Color = new Color(0.02f, 0.015f, 0.01f, 0.94f);

            Label title = screen.GetNodeOrNull<Label>("Title");
            if (title != null)
            {
                Rect2 r = Grid(0, 16, 800, 44);
                title.Position = r.Position;
                title.Size = r.Size;
                title.HorizontalAlignment = HorizontalAlignment.Center;
                title.VerticalAlignment = VerticalAlignment.Center;
                MenuSkin.TitleText(title, MenuSkin.Cream);
            }

            LayoutResultBanner(screen.GetNodeOrNull<Control>("WinBannerP1"), "NamePlayer1", scale);
            LayoutResultBanner(screen.GetNodeOrNull<Control>("WinBannerP2"), "NamePlayer2", scale);

            //The winner's own render, once, fitted inside its box and centred.
            TextureRect render = screen.GetNodeOrNull<TextureRect>("Character");
            if (render != null)
            {
                Rect2 r = Grid(230, 182, 340, 116);
                render.Position = r.Position;
                render.Size = r.Size;
                render.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                render.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            }

            Label message = screen.GetNodeOrNull<Label>("VictoryMessage");
            if (message != null)
            {
                Rect2 r = Grid(0, 300, 800, 22);
                message.Position = r.Position;
                message.Size = r.Size;
                message.HorizontalAlignment = HorizontalAlignment.Center;
                message.VerticalAlignment = VerticalAlignment.Center;
                MenuSkin.LabelText(message, MenuSkin.Cream);
            }

            //The winner's line moves up to make room for the two choices, so neither plate sits on
            //the screen edge and the pair is centred on the same grid as everything else.
            if (message != null)
            {
                Rect2 r = Grid(0, 292, 800, 20);
                message.Position = r.Position;
                message.Size = r.Size;
            }
            if (render != null)
            {
                Rect2 r = Grid(230, 178, 340, 108);
                render.Position = r.Position;
                render.Size = r.Size;
            }

            rematchChoice = LayoutResultChoice(screen, "RematchChoice", "REMATCH", 240, 318, 150, 36, Grid, out rematchChoicePlate);
            leaveChoice = LayoutResultChoice(screen, "LeaveChoice", "LEAVE", 410, 318, 150, 36, Grid, out leaveChoicePlate);
        }

        //Two plates on the results screen, built where the banner already is: REMATCH asks for
        //another match with the same rules, LEAVE goes back to the menu.
        private static Label LayoutResultChoice(Control screen, string name, string text, float x, float y, float w, float h, System.Func<float, float, float, float, Rect2> grid, out Panel plate)
        {
            Label label = screen.GetNodeOrNull<Label>(name);
            if (label == null)
            {
                plate = new Panel { Name = name + "Plate", MouseFilter = Control.MouseFilterEnum.Ignore };
                label = new Label { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                screen.AddChild(plate);
                screen.AddChild(label);
            }
            else
            {
                plate = screen.GetNodeOrNull<Panel>(name + "Plate");
            }

            Rect2 rect = grid(x, y, w, h);
            label.Position = rect.Position;
            label.Size = rect.Size;
            label.Text = text;
            MenuSkin.PlateText(label, MenuSkin.Cream);
            if (plate != null)
            {
                plate.Position = rect.Position;
                plate.Size = rect.Size;
                plate.AddThemeStyleboxOverride("panel", MenuSkin.Plate(MenuSkin.Ink, name == "RematchChoice" ? MenuSkin.Gold : MenuSkin.Muted));
            }
            return label;
        }

        private static void LayoutResultBanner(Control banner, string nameNode, float scale)
        {
            if (banner == null) return;

            Rect2 area = new Rect2(0, 0, 800 * scale, 108 * scale);
            banner.Position = new Vector2((UiScale.View.X - area.Size.X) * 0.5f, 66 * scale);
            banner.Size = area.Size;

            Label winner = banner.GetNodeOrNull<Label>("Winner");
            if (winner != null)
            {
                //The most important line on the screen, so it takes the title role in a box sized
                //for a whole name and centred on the 800-unit grid.
                winner.Position = new Vector2(200 * scale, 0);
                winner.Size = new Vector2(400 * scale, 62 * scale);
                winner.HorizontalAlignment = HorizontalAlignment.Center;
                winner.VerticalAlignment = VerticalAlignment.Center;
                MenuSkin.TitleText(winner, MenuSkin.Cream);
            }

            Label name = banner.GetNodeOrNull<Label>(nameNode);
            if (name != null)
            {
                name.Position = new Vector2(0, 60 * scale);
                name.Size = new Vector2(800 * scale, 34 * scale);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.VerticalAlignment = VerticalAlignment.Center;
                MenuSkin.LabelText(name, MenuSkin.Cream);
            }
        }

        private void ReturnToMenu()
        {
            LoadingScreenManager.Instance.LoadScene(Monitor.sceneToReturn);
        }

        //The one way out of a match: results LEAVE, back while waiting on the
        //network, the connection-lost overlay, and the CI harness all use it.
        public void LeaveMatch()
        {
            CallDeferred("ReturnToMenu");
        }

        //Online only: show the network status while syncing, waiting, refused or
        //lost, hide the debug frame counter while frames flow, and when the peer
        //drops mid-match put a notice with a working way out over the frozen
        //frame instead of leaving the player in a game that will never move.
        private void UpdateNetStatus()
        {
            if (!OnlineMatch) return;
            SakugaRollbackManager rollback = Rollback;
            if (rollback == null) return;
            if (netStatusBar != null && IsInstanceValid(netStatusBar))
                netStatusBar.Visible = Match.SelectedModeSettings.UseLAN || rollback.StatusNeedsAttention;

            bool lost = rollback.PeerLeft && Monitor.MatchState != MatchState.RESULTS;
            if (lost && disconnectOverlay == null) ShowDisconnectOverlay();
            if (!lost && disconnectOverlay != null && IsInstanceValid(disconnectOverlay))
            {
                disconnectOverlay.QueueFree();
                disconnectOverlay = null;
            }
            //Esc/back out of a wait that may never end: still syncing, selections
            //not agreed, or the peer already gone. A running round keeps its lock.
            if (Input.IsActionJustPressed("ui_cancel") &&
                Monitor.MatchState != MatchState.RESULTS &&
                (lost || !rollback.MatchRunning))
                LeaveMatch();
        }

        private void ShowDisconnectOverlay()
        {
            float scale = UiScale.Dp;
            float offsetX = UiScale.OffsetX;
            Control overlay = new Control();
            overlay.Name = "DisconnectOverlay";
            overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            overlay.MouseFilter = Control.MouseFilterEnum.Stop;
            ColorRect scrim = new ColorRect();
            scrim.Color = new Color(0.02f, 0.015f, 0.01f, 0.88f);
            scrim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            overlay.AddChild(scrim);
            Label title = new Label();
            title.Text = "CONNECTION LOST";
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.Position = new Vector2(offsetX + 100 * scale, 120 * scale);
            title.Size = new Vector2(600, 40) * scale;
            MenuSkin.TitleText(title, MenuSkin.Cream);
            overlay.AddChild(title);
            Label hint = new Label();
            hint.Text = "The other player disconnected.";
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            hint.VerticalAlignment = VerticalAlignment.Center;
            hint.Position = new Vector2(offsetX + 100 * scale, 168 * scale);
            hint.Size = new Vector2(600, 24) * scale;
            MenuSkin.LabelText(hint, MenuSkin.Muted);
            overlay.AddChild(hint);
            Button leave = new Button();
            leave.Text = "BACK TO LOBBY";
            leave.Position = new Vector2(offsetX + 310 * scale, 216 * scale);
            leave.Size = new Vector2(180, TouchButtons.PlateH) * scale;
            MenuSkin.SkinButton(leave, true);
            leave.Pressed += LeaveMatch;
            overlay.AddChild(leave);
            FighterUI.AddChild(overlay);
            disconnectOverlay = overlay;
        }

        public void Render()
        {
            RenderNodes();
            Camera.UpdateCamera(Fighters[0], Fighters[1]);
            healthHUD.UpdateHealthBars(Fighters, Monitor);
            healthHUD.UpdateHitNotifications(Notifs);
            metersHUD.UpdateMeters(Fighters);
            Curtain.FadeIntensity = Monitor.FadeScreenIntensity;
            Monitor.Render();
        }

        void RenderNodes()
        {
            foreach (SakugaNode node in Nodes)
            {
                node.Render();
            }
        }

        /// <summary>
        /// Generates the base seed to be used for generating the PRNG. The base seed is a non-random 
        /// number generated with a default string and both characters' names.
        /// </summary>
        private void GenerateBaseSeed()
        {
            string seedText = RNG.baseSeed + Fighters[0].Data.Profile.FighterName + Fighters[1].Data.Profile.FighterName;
            byte[] seedArray = Encoding.ASCII.GetBytes(seedText);
            generatedSeed = (int)Platform.GetChecksum(seedArray);
        }

        /// <summary>
        /// Generate the PRNG seed with a bunch of everchanging values. 
        /// If the values used are deterministic, the generated seed will be deterministic.
        /// </summary>
        /// <returns>a 32-bit seed number</returns>
        private int CalculateSeed()
        {
            int posX = Fighters[0].Body.FixedPosition.X + Fighters[1].Body.FixedPosition.X;
            int posY = Fighters[0].Body.FixedPosition.Y + Fighters[1].Body.FixedPosition.Y;
            int stateFrame = Fighters[0].StateManager.CurrentStateFrame + Fighters[0].StateManager.CurrentState;
            stateFrame += Fighters[1].StateManager.CurrentStateFrame + Fighters[1].StateManager.CurrentState;
            return generatedSeed + posX + posY + stateFrame + (Frame * GlobalVariables.SimulationScale) + Monitor.Clock;
        }

        public void Setup()
        {
            if (GetChildren().Count > 0)
            {
                foreach (Node child in GetChildren())
                {
                    child.QueueFree();
                }
            }

            Monitor.ResultsScreen.Visible = false;

            Inputs = new InputManager[2];
            Inputs[0] = new InputManager();
            Inputs[1] = new InputManager();

            Frame = 0;

            CreateStage();

            World = new PhysicsWorld();
            Nodes.Clear();
            Fighters = new SakugaActor[2];

            CreateFighter(0);
            CreateFighter(1);

            Fighters[0].SetAllies([Fighters[0]]);
            Fighters[1].SetAllies([Fighters[1]]);
            Fighters[0].SetOpponents([Fighters[1]]);
            Fighters[1].SetOpponents([Fighters[0]]);

            GenerateBaseSeed();
            Monitor.Initialize(Fighters, Match);
            Notifs = new HitNotifications[2]
            {
                new HitNotifications(5), 
                new HitNotifications(5)
            };

            healthHUD.Setup(Fighters);
            metersHUD.Setup(Fighters);
            
            //Silent until a track is registered and selected; the wiring stays so one plays then.
            if (Match.SelectedBGM != null) AudioManager.Instance.PlayBGM(Match.SelectedBGM);
        }

        public void CreateFighter(int playerIndex)
        {
            bool AIcontrolled = false;
            Node temp = null;
            switch (playerIndex)
            {
                case 0:
                    AIcontrolled = !Match.SelectedModeSettings.NoAI && Match.P1SelectedDevice == -1;
                    temp = Match.P1SelectedCharacter.Instantiate();
                    break;
                case 1:
                    AIcontrolled = !Match.SelectedModeSettings.NoAI && Match.P2SelectedDevice == -1;
                    temp = Match.P2SelectedCharacter.Instantiate();
                    break;
            }
            
            Fighters[playerIndex] = temp as SakugaActor;
            Fighters[playerIndex].playerID = (uint)playerIndex;
            AddActor(Fighters[playerIndex]);
            Fighters[playerIndex].Name = playerIndex + "_Fighter_" + Fighters[playerIndex].Data.Profile.ShortName;
            Fighters[playerIndex].Inputs = Inputs[playerIndex];
            Fighters[playerIndex].InitializeBrain(AIcontrolled, Match.Difficulty);
            Fighters[playerIndex].InitializePool();
        }

        public void CreateStage()
        {
            Node temp = Match.SelectedStage.Instantiate();
            AddChild(temp);
        }

        public void AddActor(SakugaNode newNode, bool isPhysicsBody = true)
        {
            newNode.Initialize((uint)Nodes.Count);
            AddChild(newNode);
            Nodes.Add(newNode);
            if (isPhysicsBody) World.AddBody((newNode as SakugaActor).Body);
        }

        public SakugaNode GetActor(int nodeID)
        {
            return Nodes[nodeID];
        }

        public void GameLoop(byte[] playerInput)
        {
            if (paused) return;

            finalSeed = CalculateSeed();
            RNG.Set(finalSeed);
            Frame++;
            Monitor.Tick();

            randomTest = new Vector3I(
                RNG.Next(),
                RNG.Next(),
                RNG.Next()
            );

            int center = (Fighters[0].Body.FixedPosition.X + Fighters[1].Body.FixedPosition.X) / 2;

            if (IsSuperFlashing)
            {
                superFlashTimer--;
                //The immunity is only supposed to last as long as the flash. A super that gets
                //interrupted never reaches its StopSuperFlash action, so the bit used to survive
                //until the next round reset. Clearing it here closes that hole for everyone.
                if (superFlashTimer <= 0 && Fighters != null)
                    foreach (SakugaActor fighter in Fighters)
                        if (fighter != null) fighter.StopSuperFlash();
            }

            foreach (var notif in Notifs)
            {
                notif.Tick();
            }

            for (int i = 0; i < Fighters.Length; i++)
            {
                if (Monitor.MatchState == MatchState.ROUND_START || Monitor.MatchState == MatchState.ROUND_END)
                {
                    Inputs[i].InsertToHistory(0);
                    continue;
                }
                if (Fighters[i].UseAI)
                {
                    Fighters[i].Brain.SelectCommand();
                    Fighters[i].Brain.UpdateCommand();
                    continue;
                }

                PlayerInputs combinedInput = 0;
                combinedInput |= (PlayerInputs)playerInput[i * InputSize];
                combinedInput |= (PlayerInputs)(playerInput[(i * InputSize) + 1] << 8);
                Inputs[i].InsertToHistory(combinedInput);
            }

            for (int i = 0; i < Nodes.Count; i++)
                Nodes[i].PreTick();

            for (int i = 0; i < Nodes.Count; i++)
                Nodes[i].Tick();

            World.HitsEnabled = Monitor.MatchState == MatchState.ROUND_RUNNING;
            World.Simulate();

            if (Fighters[0].Body.FixedPosition.X < Fighters[1].Body.FixedPosition.X)
            { Fighters[0].Body.UpdateSide(true); Fighters[1].Body.UpdateSide(false); }
            else if (Fighters[0].Body.FixedPosition.X > Fighters[1].Body.FixedPosition.X)
            { Fighters[0].Body.UpdateSide(false); Fighters[1].Body.UpdateSide(true); }

            for (int i = 0; i < Fighters.Length; i++)
            {
                Fighters[i].Body.FixedPosition.X = Mathf.Clamp(
                    Fighters[i].Body.FixedPosition.X,
                    center - GlobalVariables.MaxPlayersDistance / 2,
                    center + GlobalVariables.MaxPlayersDistance / 2
                );
                Fighters[i].Body.UpdateColliders();
                if (!Match.SelectedModeSettings.CanKO)
                {
                    if (Fighters[i].Parameters.Health.CurrentValue <= 0)
                        Fighters[i].Parameters.Health.CurrentValue = 1;
                    if (!Fighters[i].OnHitstun() && Fighters[i].StateManager.CurrentStateType() != StateType.HIT_REACTION)
                        Fighters[i].Parameters.Health.CurrentValue = Fighters[i].Data.MaxHealth;
                }
                if (Match.SelectedModeSettings.AutoFillResources)
                {
                    if (Fighters[i].StateManager.CurrentStateType() <= StateType.MOVEMENT)
                    {
                        Fighters[i].Parameters.SuperGauge.CurrentValue = Fighters[i].Data.MaxSuperGauge;
                    }    
                }
            }
            
            for (int i = 0; i < Nodes.Count; i++)
                Nodes[i].LateTick();
        }

        public override void _UnhandledInput(InputEvent @event)
		{
			if (@event is InputEventKey eventKey)
            {
                if (eventKey.Pressed && eventKey.Keycode == Key.F10 && Match.SelectedModeSettings.AllowShowHitboxes)
                {
                    ShowHitboxes = !ShowHitboxes;
                }

                if (!Match.SelectedModeSettings.AllowUseDebugCommands) return;

                if (eventKey.Pressed && eventKey.Keycode == Key.F1)
                {
                    if (eventKey.ShiftPressed)
                        Fighters[0].Parameters.Health.SetHealth(0);
                    else
                        Fighters[0].Parameters.Health.RemoveHealth(100);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F2)
                {
                    if (eventKey.ShiftPressed)
                        Fighters[1].Parameters.Health.SetHealth(0);
                    else
                        Fighters[1].Parameters.Health.RemoveHealth(100);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F3)
                {
                    if (eventKey.ShiftPressed)
                        Fighters[0].Parameters.Health.SetHealth(Fighters[0].Data.MaxHealth);
                    else
                        Fighters[0].Parameters.Health.AddHealth(100);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F4)
                {
                    if (eventKey.ShiftPressed)
                        Fighters[1].Parameters.Health.SetHealth(Fighters[1].Data.MaxHealth);
                    else
                        Fighters[1].Parameters.Health.AddHealth(100);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F5)
                {
                    Fighters[0].Parameters.SuperGauge.SetSuperGauge(Fighters[0].Data.MaxSuperGauge);
                    Fighters[0].Parameters.BurstGauge.SetBurstGauge(Fighters[0].Data.MaxBurst);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F6)
                {
                    Fighters[1].Parameters.SuperGauge.SetSuperGauge(Fighters[1].Data.MaxSuperGauge);
                    Fighters[1].Parameters.BurstGauge.SetBurstGauge(Fighters[1].Data.MaxBurst);
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F7)
                {
                    if (eventKey.ShiftPressed)
                        Monitor.ResetTimer();
                    else
                        Monitor.Clock = 0;
                }
                if (eventKey.Pressed && eventKey.Keycode == Key.F11)
                {
                    Fighters[0].Reset();
                    Fighters[1].Reset();
                }
            }
        }

        //The Android back button used to close the app mid-match, because the
        //project let the system handle it. It now does what a player expects:
        //resume if paused, pause if a round is running, leave the results screen
        //if the match is over. A locked mode (no pause allowed) ignores it.
        public override void _Notification(int what)
        {
            base._Notification(what);
            if ((long)what != NotificationWMGoBackRequest) return;
            if (Monitor == null || Match == null) return;

            if (paused) { CallDeferred("PauseControl", false); return; }
            //Online, back is the way out of a network wait or a dropped peer, even
            //mid-round: pause is locked there, so without this the frozen frame
            //had no exit at all. A running round with a live peer still ignores it.
            if (OnlineMatch)
            {
                SakugaRollbackManager rollback = Rollback;
                if (rollback != null && Monitor.MatchState != MatchState.RESULTS &&
                    (rollback.PeerLeft || !rollback.MatchRunning))
                {
                    LeaveMatch();
                    return;
                }
            }
            if (Monitor.MatchState == MatchState.RESULTS)
            {
                //Back follows the same guard the plates do: a player still mashing must not skip
                //the results before they have been seen.
                if (resultsShownAt != 0 && Time.GetTicksMsec() - resultsShownAt < ResultsGuardMsec) return;
                CallDeferred("ReturnToMenu");
                return;
            }
            if (Match.AllowsPause && Monitor.MatchState == MatchState.ROUND_RUNNING)
                CallDeferred("PauseControl", true);
            else if (Monitor.MatchState != MatchState.ROUND_RUNNING)
            {
                //The countdown, round end, win card and outro ignored back completely, so on a
                //phone the back gesture did nothing there and the game read as frozen. A locked
                //match still ignores it while a round is live.
                CallDeferred("ReturnToMenu");
            }
        }

        public void PauseControl(bool pause)
        {
            if (!Match.AllowsPause) return;
            //Only pausing needs a live round. Resuming used to be gated the same way, so a round
            //that ended between the two calls left the pause menu open for good.
            if (pause && Monitor.MatchState != MatchState.ROUND_RUNNING) return;

            paused = pause;
            PauseScreen.CallPauseMenu(paused);

            //The overlay stays live while the simulation is frozen, so a press made during the
            //pause would land the moment the match resumes. Let go of everything and hide it.
            if (touchControls != null)
            {
                if (paused) touchControls.ReleaseInputs();
                touchControls.Visible = !paused;
            }
        }

        public void PlayHitNotificationByIndex(int playerIndex, int notifIndex)
        {
            HitNotificationElement hitNotif = notifications.Elements[notifIndex];
            PlayHitNotification(playerIndex, hitNotif.NotificationName, hitNotif.AnnouncerVoiceLine);
        }

        public bool WaitingForFirstStrike()
        {
            return Monitor.CurrentRound == 0 && Match.SelectedModeSettings.CanKO && 
                Fighters[0].Parameters.Health.CurrentValue == Fighters[0].Data.MaxHealth && 
                Fighters[1].Parameters.Health.CurrentValue == Fighters[1].Data.MaxHealth;
        }

        public void PlayHitNotification(int playerIndex, string name, int announcerLine)
        {
            // Spawn notification on screen
            Notifs[playerIndex].Notify(name);
            AudioManager.Instance.PlayAnnouncerClip(announcerLine);
        }

        // Generate inputs for your game
        public byte[] ReadInputs(int id, int inputSize)
        {
            if (id < 0) return new byte[inputSize];

            PlayerInputs input = 0;

            string prefix = GlobalFunctions.GetPlayerPrefix(id);

            if (Input.IsActionPressed(prefix + "_up") && !Input.IsActionPressed(prefix + "_down"))
                input |= PlayerInputs.UP;

            if (!Input.IsActionPressed(prefix + "_up") && Input.IsActionPressed(prefix + "_down"))
                input |= PlayerInputs.DOWN;

            if (Input.IsActionPressed(prefix + "_left") && !Input.IsActionPressed(prefix + "_right"))
                input |= PlayerInputs.LEFT;

            if (!Input.IsActionPressed(prefix + "_left") && Input.IsActionPressed(prefix + "_right"))
                input |= PlayerInputs.RIGHT;

            if (Input.IsActionPressed(prefix + "_face_a"))
                input |= PlayerInputs.FACE_A;

            if (Input.IsActionPressed(prefix + "_face_b"))
                input |= PlayerInputs.FACE_B;

            if (Input.IsActionPressed(prefix + "_face_c"))
                input |= PlayerInputs.FACE_C;

            if (Input.IsActionPressed(prefix + "_face_d"))
                input |= PlayerInputs.FACE_D;
            
            if (Input.IsActionPressed(prefix + "_face_e"))
                input |= PlayerInputs.FACE_E;

            if (Input.IsActionPressed(prefix + "_face_f"))
                input |= PlayerInputs.FACE_F;

            if (Input.IsActionPressed(prefix + "_face_g"))
                input |= PlayerInputs.FACE_G;

            if (Input.IsActionPressed(prefix + "_face_h"))
                input |= PlayerInputs.FACE_H;

            //The touch stick writes how far the thumb is from the middle into the free bits, so the
            //walk speed travels with the input and survives rollback and the network. A device the
            //stick is not driving leaves them at zero, which reads as full speed.
            int walkMagnitude = TouchControls.MagnitudeFor(id);
            if (walkMagnitude > 0)
                input |= (PlayerInputs)(walkMagnitude << (int)PlayerInputs.WALK_MAGNITUDE_SHIFT);

            /*if (Input.IsActionPressed(prefix + "_macro_ab"))
                input |= Global.INPUT_FACE_A | Global.INPUT_FACE_B;

            if (Input.IsActionPressed(prefix + "_macro_ac"))
                input |= Global.INPUT_FACE_A | Global.INPUT_FACE_C;
            
            if (Input.IsActionPressed(prefix + "_macro_bc"))
                input |= Global.INPUT_FACE_B | Global.INPUT_FACE_C;

            if (Input.IsActionPressed(prefix + "_macro_abc"))
                input |= Global.INPUT_FACE_A | Global.INPUT_FACE_B | Global.INPUT_FACE_C;

            if (Input.IsActionPressed(prefix + "_macro_abcd"))
                input |= Global.INPUT_FACE_A | Global.INPUT_FACE_B | Global.INPUT_FACE_C | Global.INPUT_FACE_D;*/
        
            return BitConverter.GetBytes((ushort)input);
        }

        public byte[] SaveState()
        {
            State.GetStateData(ref Instance);
            return MessagePackSerializer.Serialize(State);
        }

        public void LoadState(byte[] stateBuffer)
        {
            State = MessagePackSerializer.Deserialize<GameManagerState>(stateBuffer);
            State.SetStateData(ref Instance);
        }

        public byte[] GetLocalInput(int PlayerID, int InputSize)
        {
            return ReadInputs(Match.GetInputDevice(PlayerID), InputSize);
        }
    }
}
