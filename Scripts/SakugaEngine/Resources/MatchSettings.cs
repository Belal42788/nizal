using Godot;
using System;

namespace SakugaEngine.Resources
{
    [GlobalClass]
    public partial class MatchSettings : Resource
    {
        [ExportCategory("Main Settings")]
        [Export] public GameModeSettings[] GameModes;
        [Export] public int SelectedMode;
        [Export] public int TimeLimit = -1;
        [Export] public int RoundsToWin = 2;
        [Export] public Global.BotDifficulty Difficulty = Global.BotDifficulty.MEDIUM;
        [ExportCategory("Player 1")]
        [Export] public PackedScene P1SelectedCharacter;
        [Export] public int P1SelectedDevice = -1; // -1 = CPU player
        [ExportCategory("Player 2")]
        [Export] public PackedScene P2SelectedCharacter;
        [Export] public int P2SelectedDevice = -1; // -1 = CPU player
        [ExportCategory("Stage and Music")]
        [Export] public PackedScene SelectedStage;
        [Export] public AudioStream SelectedBGM;
        [ExportCategory("Online Settings")]
        [Export] public string OnlineP1Name;
        [Export] public Texture2D OnlineP1PlatformIcon;
        [Export] public string OnlineP2Name;
        [Export] public Texture2D OnlineP2PlatformIcon;
        [Export] public bool IsSpectator;
        [Export] public int PlayerID;
        [Export] public int SpectatorCount;

        public GameModeSettings SelectedModeSettings => GameModes[SelectedMode];

        //Pause is local UI state, not part of the rollback simulation.
        public bool AllowsPause => SelectedModeSettings.NetcodeMode != Global.NetcodeMode.ONLINE
            && SelectedModeSettings.PauseMode != Global.PauseMode.LOCK;

        //The device that confirmed Input Select is local. The lobby assigns the
        //network seat afterwards, so neither player-selection slot identifies it.
        public int OnlineLocalDevice { get; set; } = -1;

        public int GetInputDevice(int playerId)
        {
            if (SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE)
                return !IsSpectator && playerId == PlayerID ? OnlineLocalDevice : -1;

            return playerId switch { 0 => P1SelectedDevice, 1 => P2SelectedDevice, _ => -1 };
        }

        public int GetTouchInputDevice()
        {
            if (SelectedModeSettings.NetcodeMode == Global.NetcodeMode.ONLINE)
                return GetInputDevice(PlayerID);

            //The overlay is the touch player's controller, and a touch player is one of the two
            //keyboard seats (devices 0 and 1); pads are 2 and 3. It used to prefer P1's device
            //whatever it was, so a gamepad on P1 left the touch player on P2 with no controls.
            bool p1Pad = IsControllerDevice(P1SelectedDevice);
            bool p2Pad = IsControllerDevice(P2SelectedDevice);

            if (p1Pad && p2Pad) return -1;
            if (p1Pad) return P2SelectedDevice;
            if (p2Pad) return P1SelectedDevice;

            return P1SelectedDevice >= 0 ? P1SelectedDevice : P2SelectedDevice;
        }

        private static bool IsControllerDevice(int device) => device >= 2;
    }
}
