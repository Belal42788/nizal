using Godot;
using PleaseResync;

namespace SakugaEngine.Game
{
    public partial class SakugaRollbackManager : PleaseResyncManager
    {
        //Bump whenever the input word or simulation rules change in a way an older build
        //would misread. Version 2 is the analog walk magnitude in bits 12-15: a build from
        //before it does not mask those bits, so meeting one online desyncs at the first
        //partial thumb deflection instead of refusing the match.
        private const int NetplayProtocolVersion = 3;

        [Export] private GameManager GameManager;

        //Mode, both characters, the stage and the round rules: if any of those differ between the
        //two peers, the match would desync, so it is refused with the difference shown. The clock
        //and the rounds to win were left out before, so two phones with different settings met
        //the first clock-out on different clocks and split there.
        protected override ulong MatchFingerprint
        {
            get
            {
                string material = string.Join("|",
                    "nizal-netplay-v" + NetplayProtocolVersion,
                    GameManager.Match.SelectedModeSettings.ModeName,
                    GameManager.Match.TimeLimit.ToString(),
                    GameManager.Match.RoundsToWin.ToString(),
                    GameManager.Match.P1SelectedCharacter == null ? "-" : GameManager.Match.P1SelectedCharacter.ResourcePath,
                    GameManager.Match.P2SelectedCharacter == null ? "-" : GameManager.Match.P2SelectedCharacter.ResourcePath,
                    GameManager.Match.SelectedStage == null ? "-" : GameManager.Match.SelectedStage.ResourcePath);
                ulong hash = 1469598103934665603UL;
                foreach (char c in material) { hash ^= c; hash *= 1099511628211UL; }
                return hash == 0 ? 1 : hash;
            }
        }

        protected override string MatchDescription
        {
            get
            {
                string p1 = GameManager.Match.P1SelectedCharacter == null ? "-" : GameManager.Match.P1SelectedCharacter.ResourcePath.GetFile();
                string p2 = GameManager.Match.P2SelectedCharacter == null ? "-" : GameManager.Match.P2SelectedCharacter.ResourcePath.GetFile();
                string stage = GameManager.Match.SelectedStage == null ? "-" : GameManager.Match.SelectedStage.ResourcePath.GetFile();
                return $"{p1} vs {p2} on {stage} (netplay v{NetplayProtocolVersion})";
            }
        }

        //The epoch separates one match of a room from the next on the same ports:
        //the previous match's socket refuses the rematch connection instead of
        //accepting it and then closing under the peer who dialled first.
        protected override string RoomKey =>
            (string.IsNullOrEmpty(NetplayConfig.RoomCode) ? "ok" : NetplayConfig.RoomCode)
            + "#" + NetplayConfig.MatchEpoch;

        public override void _Ready()
        {
            base._Ready();
            GameManager.InputSize = InputSize;
            //The lobby has already decided who this instance is and where the other player is.
            if (NetplayConfig.Configured)
                CreatePlayerConnections(NetplayConfig.Addresses, NetplayConfig.Ports);
            UseLAN = GameManager.Match.SelectedModeSettings.UseLAN;

            GD.Print($"Starting {GameManager.Match.SelectedModeSettings.ModeName} mode.");

            if (GameManager.Match.SelectedModeSettings.AutoStart)
            {
                switch(GameManager.Match.SelectedModeSettings.NetcodeMode)
                {
                    case Global.NetcodeMode.LOCAL:
                        LocalGame(2);
                        break;
                    case Global.NetcodeMode.ONLINE:
                        OnlineGame(GameManager.Match.IsSpectator, 2, (uint)GameManager.Match.SpectatorCount, (uint)GameManager.Match.PlayerID);
                        break;
                    case Global.NetcodeMode.REPLAY:
                        ReplayMode(2);
                        break;
                }
            }
        }

        public override void OnlineGame(bool spectate, uint players, uint spectators, uint ID)
        {
            StartOnlineGame(GameManager, spectate, players, spectators, ID);
        }

        public override void LocalGame(uint players)
        {
            StartOfflineGame(GameManager, players);
        }

        public override void ReplayMode(uint players)
        {
            StartReplay(GameManager, players);
        }
    }
}
