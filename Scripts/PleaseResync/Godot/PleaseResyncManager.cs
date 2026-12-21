using Godot;
using System;
using System.Collections.Generic;
using System.Threading;

namespace PleaseResync
{
    public partial class PleaseResyncManager : Node
    {
        [Export] public bool SyncTest;
        private Label SimulationInfo;
        private Label RollbackInfo;
        private Label PingInfo;

        private bool Spectating;
        private volatile bool Started;
        private bool Replay;

        public bool UseLAN = false;
        //What this side is about to play; overridden by the game. Compared with the peer's answer
        //before frames start, because two peers playing different matches is a desync.
        protected virtual ulong MatchFingerprint => 0;
        protected virtual string MatchDescription => "";
        private bool MatchConfigDifferent =>
            session != null && !session.IsOffline() && session.RemoteMatchFingerprint != 0 &&
            session.RemoteMatchFingerprint != session.LocalMatchFingerprint;
        //Frames start only when both sides have each other's answer and they agree.
        private bool MatchConfigAgreed =>
            session == null || session.IsOffline() ||
            (session.RemoteMatchFingerprint == session.LocalMatchFingerprint && session.RemoteAcknowledged);
        public string MatchGateText = "";

        //Rematch: the game asks for another match with the same rules, and both players have to ask.
        //Offline there is nobody else to ask, so a single vote is the whole agreement.
        public bool LocalRematchVote => session != null && (session.IsOffline() || session.LocalRematchVote);
        public bool RemoteRematchVote => session == null || session.IsOffline() || session.RemoteRematchVote;
        public bool RematchAgreed => LocalRematchVote && RemoteRematchVote;
        public bool PeerLeft => session != null && !session.IsOffline() &&
            (session.RemoteDisconnected ||
             (adapter is LiteNetLibSessionAdapter lite && lite.PeerLost));
        //Frames are flowing with the peer's selections agreed. Before this the player
        //is waiting on the network and must be able to see that and back out; after
        //it, a disconnect is a lost peer, not a wait.
        public bool MatchRunning => session != null && !session.IsOffline() &&
            MatchConfigAgreed && session.IsRunning() && !PeerLeft;
        public bool StatusNeedsAttention => session != null && !session.IsOffline() &&
            (!MatchRunning || !string.IsNullOrEmpty(NetFailure));

        public void VoteRematch()
        {
            if (session == null) return;
            //Polling resends the vote until the other side's arrives, so setting the flag is the send.
            session.LocalRematchVote = true;
        }
        //Overridden by the game so a room can require a shared code.
        protected virtual string RoomKey => "ok";
        [Export] protected bool UseSeparateThread = false;
        [Export] protected ushort FrameDelay = 2;
        [Export] protected ushort SimulatedFrameDelay = 0;
        [Export] protected ushort SpectatorDelay = 30;
        [Export] public uint MaxPlayers = 2;
        [Export] public uint MaxSpectators = 8;
        [Export] protected uint InputSize = 1;
        private uint DEVICE_ID;
        private uint PingId;

        //Sized from MaxPlayers/MaxSpectators in _Ready. These were fixed at two entries
        //while the panel allows eight spectators, so a third spectator wrote past the
        //end of the array and crashed before the match could start.
        string[] PlayerAddresses = { "127.0.0.1", "127.0.0.1" };
        string[] SpectatorAddresses = { "127.0.0.1", "127.0.0.1" };

        int[] PlayerPorts = { 7001, 7002 };
        int[] SpectatorPorts = { 8001, 8002 };

        public IGameState sessionState;

        SessionAdapter adapter;
        Session session;
        byte[] LastInput;
        List<SessionAction> sessionActions;
        string InputDebug;
        string SimulationText;
        string PingText;
        string RollbackText;
        List<ReplayInputs> RecordedInputs = new List<ReplayInputs>();
        //Neutral input for a frame that was never recorded, sized for this session.
        private byte[] _neutralInputs = Array.Empty<byte>();
        //Surfaced to the player instead of a silent failure: dial exhaustion or a port we could not open.
        public string NetFailure = "";
        //A crash inside the rollback loop (save/load/simulate) used to repeat every
        //physics frame behind a silent "Syncing..." forever. Trip once, show it, stop.
        private bool _loopCrashed;

        private Thread GameThread;
        private System.Threading.Mutex mutex = new System.Threading.Mutex();

        private string ShowPingInfo(uint id)
        {
            return session.AllDevices[id].GetRTT().ToString();
        }

        public override void _Ready()
        {
            PlayerAddresses = Sized(PlayerAddresses, MaxPlayers, "127.0.0.1");
            SpectatorAddresses = Sized(SpectatorAddresses, MaxSpectators, "127.0.0.1");
            PlayerPorts = Sized(PlayerPorts, MaxPlayers, 7001);
            SpectatorPorts = Sized(SpectatorPorts, MaxSpectators, 8001);

            SimulationInfo = GetTree().Root.GetNode<Label>("Root/CanvasLayer/PleaseResync_UI/Connection_Status/Simulation_Info");
            RollbackInfo = GetTree().Root.GetNode<Label>("Root/CanvasLayer/GameHUD_Foreground/ConnectionStatus/RollbackInfo");
            PingInfo = GetTree().Root.GetNode<Label>("Root/CanvasLayer/GameHUD_Foreground/ConnectionStatus/PingInfo");
            RecordedInputs.Add(new ReplayInputs());

            if (SimulationInfo != null) SimulationInfo.Text = "";
            if (RollbackInfo != null) RollbackInfo.Text = "";
            if (PingInfo != null) PingInfo.Text = "";
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!Started) return;

            if (!UseSeparateThread) GameLoop();
            mutex.WaitOne();
            if (Started) sessionState?.Render();
            mutex.ReleaseMutex();
            if (!Started) return;

            if (adapter is LiteNetLibSessionAdapter liteAdapter)
            {
                if (!liteAdapter.Bound)
                    NetFailure = $"Could not open port {PlayerPorts[DEVICE_ID]}";
                else if (!string.IsNullOrEmpty(liteAdapter.Rejected))
                    NetFailure = liteAdapter.Rejected;
                //Dialling has no failure state any more: it retries until the other
                //player arrives or this player backs out, and the waiting text says so.
                if (MatchRunning)
                {
                    liteAdapter.ExpectPeer = true;
                    liteAdapter.StopRedialing();
                }
            }
            if (SimulationInfo != null) SimulationInfo.Text = NotificationText();
            if (RollbackInfo != null) RollbackInfo.Text = RollbackText;
            if (PingInfo != null) PingInfo.Text = PingText;
        }

        public override void _ExitTree()
        {
            //A match owns its UDP socket. Release it when leaving for the lobby so the
            //next match can bind the same role port without restarting the app.
            CloseGame();
        }

        private static T[] Sized<T>(T[] source, uint length, T fill)
        {
            T[] result = new T[length];
            for (int i = 0; i < result.Length; i++)
                result[i] = i < source.Length ? source[i] : fill;
            return result;
        }

        public void CreatePlayerConnections(string[] IPAdresses, ushort[] ports)
        {
            PlayerAddresses = Sized(PlayerAddresses, (uint)IPAdresses.Length, "127.0.0.1");
            PlayerPorts = Sized(PlayerPorts, (uint)ports.Length, 7001);
            for (uint i = 0; i < IPAdresses.Length; i++)
            {
                if (IPAdresses[i] != "") PlayerAddresses[i] = IPAdresses[i];
                if (ports[i] > 0) PlayerPorts[i] = ports[i];
            }
        }
        
        public void CreateSpectatorConnections(string[] IPAdresses, ushort[] ports)
        {
            SpectatorAddresses = Sized(SpectatorAddresses, (uint)IPAdresses.Length, "127.0.0.1");
            SpectatorPorts = Sized(SpectatorPorts, (uint)ports.Length, 8001);
            for (uint i = 0; i < IPAdresses.Length; i++)
            {
                if (IPAdresses[i] != "") SpectatorAddresses[i] = IPAdresses[i];
                if (ports[i] > 0) SpectatorPorts[i] = ports[i];
            }
        }

        protected void StartOnlineGame(IGameState state, bool spectate, uint playerCount, uint spectatorCount, uint ID)
        {
            DEVICE_ID = ID;
            sessionState = state;
            sessionState.Setup();
            LastInput = new byte[InputSize];

            //if (UseLAN)
            adapter = new LiteNetLibSessionAdapter(PlayerAddresses[DEVICE_ID], (ushort)PlayerPorts[DEVICE_ID]);
            //Device 0 hosts: it listens and accepts. Everyone else dials, so only one side initiates.
            if (adapter is LiteNetLibSessionAdapter liteAdapter)
            {
                liteAdapter.ConnectOnAdd = DEVICE_ID != 0;
                liteAdapter.RoomKey = RoomKey;
            }
            //else
                //adapter = new EOSSessionAdapter();

            if (!spectate)
            {
                session = new Peer2PeerSession(InputSize, playerCount, MaxPlayers, false, adapter);
                session.SetLocalDevice(DEVICE_ID, 1, FrameDelay);

                for (uint i = 0; i < playerCount; i++)
                {
                    if (i != DEVICE_ID)
                    {
                        //if (UseLAN)
                        session.AddRemoteDevice(i, 1, LiteNetLibSessionAdapter.CreateRemoteConfig(PlayerAddresses[i], (ushort)PlayerPorts[i]));
                        //else
                            //session.AddRemoteDevice(i, 1, EOSManager.Instance.PlayerIds[i]);
                        PingId = i;

                        GD.Print($"Device {i} created");
                    }
                }
                // Add spectators
                if (DEVICE_ID < playerCount)
                {
                    for (uint i = 0; i < spectatorCount; i++)
                    {
                        //if (UseLAN)
                        //{
                        if (i % playerCount != DEVICE_ID) continue;
                        session.AddSpectatorDevice(LiteNetLibSessionAdapter.CreateRemoteConfig(SpectatorAddresses[i], (ushort)SpectatorPorts[i]));
                        //}
                        //else
                        //{
                            //if (EOSManager.Instance.SpectatorIds[i] == null) continue;
                            //session.AddSpectatorDevice(EOSManager.Instance.SpectatorIds[i]);
                        //}
                    }
                }
            }
            else
            {
                // Let's spectate!
                session = new SpectatorSession(InputSize, playerCount, adapter, SpectatorDelay);
                // be sure to pass ALL the players as in player count
                uint targetDevice = DEVICE_ID % playerCount;
                //if (UseLAN)
                session.AddRemoteDevice(targetDevice, playerCount, LiteNetLibSessionAdapter.CreateRemoteConfig(PlayerAddresses[targetDevice], (ushort)PlayerPorts[targetDevice]));
                //else
                    //session.AddRemoteDevice(targetDevice, playerCount, EOSManager.Instance.PlayerIds[targetDevice]);
                GD.Print($"Spectator device id {DEVICE_ID} connected to player ID {targetDevice}");
            }

            ResetRecording();
            Spectating = spectate;
            Replay = false;
            Started = true;
            session.LocalMatchFingerprint = MatchFingerprint;
            session.LocalMatchDescription = MatchDescription;

            StartGameThread();
        }

        protected void StartOfflineGame(IGameState state, uint playerCount)
        {
            sessionState = state;
            sessionState.Setup();
            session = new Peer2PeerSession(InputSize, 1, playerCount, true, null);
            LastInput = new byte[(int)(playerCount * InputSize)];
            session.SetLocalDevice(0, playerCount, SimulatedFrameDelay);

            if (RollbackInfo != null) RollbackInfo.Text = "";
            if (PingInfo != null) PingInfo.Text = "";

            ResetRecording();
            Spectating = false;
            Replay = false;
            Started = true;

            StartGameThread();
        }

        protected void StartReplay(IGameState state, uint playerCount)
        {
            sessionState = state;
            sessionState.Setup();
            session = new Peer2PeerSession(InputSize, 1, playerCount, true, null);
            LastInput = new byte[(int)(playerCount * InputSize)];
            session.SetLocalDevice(0, playerCount, SimulatedFrameDelay);

            if (RollbackInfo != null) RollbackInfo.Text = "";
            if (PingInfo != null) PingInfo.Text = "";

            //The recording is the thing being replayed: it must not be cleared here.
            if (RecordedInputs.Count == 0)
            {
                NetFailure = "Nothing to replay";
                return;
            }
            Spectating = false;
            Replay = true;
            Started = true;

            StartGameThread();
        }

        private void GameThreadLoop()
        {
            long threadStartTime;
            long threadEndTime;
            while (Started)
            {
                threadStartTime = Platform.GetCurrentTimeMS();
                mutex.WaitOne();
                if (Started) GameLoop();
                mutex.ReleaseMutex();
                threadEndTime = Platform.GetCurrentTimeMS();
                int sleepTime = (int)((1 / 60f) * 1000);
                int threadTime = (int)(threadEndTime - threadStartTime);
                //GD.Print(threadEndTime - threadStartTime);
                Thread.Sleep(Math.Max(sleepTime - threadTime, 0));
            }
        }

        private void GameLoop()
        {
            if (_loopCrashed) return;
            try { GameLoopInner(); }
            catch (Exception ex)
            {
                _loopCrashed = true;
                NetFailure = "Match stopped: internal error. Please go back and try again.";
                GD.PushError($"PleaseResync loop crashed, stopping match: {ex}");
            }
        }

        private void GameLoopInner()
        {
            if (!session.IsOffline()) session.Poll();

            if (MatchConfigDifferent)
            {
                MatchGateText = $"Selections differ: you have {session.LocalMatchDescription}, they have {session.RemoteMatchDescription}";
                return;
            }
            if (!MatchConfigAgreed)
            {
                bool connected = !(adapter is LiteNetLibSessionAdapter liteAdapter) ||
                    liteAdapter.HasConnectedPeer;
                MatchGateText = session != null && session.RemoteMatchFingerprint == 0
                    ? connected
                        ? "Waiting for the other player's selections..."
                        : "Waiting for the other player to join... (Back to leave)"
                    : "Waiting for the other player to confirm they received yours...";
                return;
            }
            MatchGateText = "";

            if (session.IsRunning())
            {
                if (Replay)
                    LastInput = ReadInputs(session.Frame());
                else if (!session.IsOffline())
                {
                    //Online: one slot per device, and it is this device's own slot. Sampling slot 0
                    //on both peers is what stopped a guest from ever playing as player 2.
                    byte[] inputs = SyncTest ? GetRandomInput() : sessionState.GetLocalInput((int)DEVICE_ID, (int)InputSize);
                    if (LastInput == null || LastInput.Length != InputSize) LastInput = new byte[InputSize];
                    Array.Copy(inputs, 0, LastInput, 0, Math.Min(inputs.Length, LastInput.Length));
                }
                else
                    for (int i = 0; i < LastInput.Length / InputSize; i++)
                    {
                        byte[] inputs = SyncTest ? GetRandomInput() : sessionState.GetLocalInput(i, (int)InputSize);
                        Array.Copy(inputs, 0, LastInput, i * InputSize, inputs.Length);
                    }

                sessionActions = session.AdvanceFrame(LastInput);

                foreach (var action in sessionActions)
                {
                    switch (action)
                    {
                        case SessionAdvanceFrameAction AFAction:
                            InputDebug = InputConstructor(AFAction.Inputs);
                            sessionState.GameLoop(AFAction.Inputs);
                            if (!Replay) RecordInput(AFAction.Frame, AFAction.Inputs);
                            break;
                        case SessionLoadGameAction LGAction:
                            sessionState.LoadState(LGAction.Load());
                            break;
                        case SessionSaveGameAction SGAction:
                            byte[] state = sessionState.SaveState();
                            SGAction.Save(state, Platform.GetChecksum(state));
                            break;
                    }
                }

                if (Spectating)
                {
                    SimulationText = $"Spectating...";
                    RollbackText = "";
                    PingText = "";
                }
                else
                {
                    string FrameCounter = session.IsOffline() ? $"{session.Frame()}" : $"{session.Frame()} ({session.RemoteFrame()} | {session.FrameAdvantage()} | {session.RemoteFrameAdvantage()})";

                    SimulationText = FrameCounter + $" || ( {InputDebug} )";
                    if (!session.IsOffline())
                    {
                        RollbackText = "RBF: " + session.AverageRollbackFrames();
                        PingText = "Ping: " + ShowPingInfo(PingId) + " ms";
                    }
                }

                if (Replay && session.Frame() >= RecordedInputs.Count)
                    CloseGame();
            }
        }

        private void StartGameThread()
        {
            if (!UseSeparateThread) return;

            GameThread = new Thread(() => GameThreadLoop());
            GameThread.IsBackground = true;
            GameThread.Start();
        }

        private string NotificationText()
        {
            if (PeerLeft) return "Connection lost.";
            if (!string.IsNullOrEmpty(NetFailure)) return NetFailure;
            if (!string.IsNullOrEmpty(MatchGateText)) return MatchGateText;
            if (Spectating) return SimulationText;

            switch (session.State())
            {
                default:
                    return "";
                case 0:
                    return "Syncing...";
                case 1:
                    return SimulationText;
                case 2:
                    return "Connection lost.";
                case 3:
                    return "Fatal desync detected.";
            }
        }

        public void CloseGame()
        {
            Started = false;
            //The optional worker must stop polling before its socket is closed. Replay may
            //call CloseGame from within that worker, so never try to join the current thread.
            Thread worker = GameThread;
            if (worker != null && worker != Thread.CurrentThread) worker.Join();
            GameThread = null;
            Spectating = false;
            Replay = false;
            sessionState = null;
            Interlocked.Exchange(ref adapter, null)?.Close();
            if (GodotObject.IsInstanceValid(SimulationInfo))
                SimulationInfo.SetDeferred(Label.PropertyName.Text, "Disconnected");
        }

        private string InputConstructor(byte[] PlayerInputs)
        {
            string finalString = " ";

            for (int i = 0; i < PlayerInputs.Length; i++)
            {
                finalString += PlayerInputs[i].ToString() + " ";
                if (i < PlayerInputs.Length - 1) finalString += ":: ";
            }

            return finalString;
        }

        //A recording that survives into the next match is a corruption waiting for the second game.
        private void ResetRecording()
        {
            _neutralInputs = new byte[LastInput == null ? InputSize : LastInput.Length];
            RecordedInputs.Clear();
            RecordedInputs.Add(new ReplayInputs(_neutralInputs));
        }

        private void RecordInput(int frame, byte[] inputs)
        {
            //Frames do not always arrive in order or one at a time (rollback replays frames),
            //so grow the recording to cover the frame instead of assuming it is the next one.
            while (frame >= RecordedInputs.Count)
                RecordedInputs.Add(new ReplayInputs(_neutralInputs));

            RecordedInputs[frame] = new ReplayInputs(inputs);
        }

        private byte[] ReadInputs(int frame)
        {
            if (frame < 0 || frame >= RecordedInputs.Count) return _neutralInputs;
            byte[] stored = RecordedInputs[frame].inputs;
            if (stored == null || stored.Length == 0) return _neutralInputs;
            return stored;
        }

        private byte[] GetRandomInput()
        {
            byte[] cnv = new byte[InputSize];
            for (int i = 0; i < cnv.Length; i++)
            {
                cnv[i] = (byte)Platform.GetRandomUnsignedShort();
            }

            return cnv;
        }

        public virtual void OnlineGame(bool spectate, uint players, uint spectators, uint ID) {}
        public virtual void LocalGame(uint players) {}
        public virtual void ReplayMode(uint players) {}
    }

    public struct ReplayInputs
    {
        public byte[] inputs;

        public ReplayInputs()
        {
            inputs = Array.Empty<byte>();
        }

        public ReplayInputs(byte[] i)
        {
            inputs = i;
        }
    };
}
