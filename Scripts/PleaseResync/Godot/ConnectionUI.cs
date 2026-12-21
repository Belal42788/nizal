using Godot;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace PleaseResync
{
    public partial class ConnectionUI : Control
    {
        //private const uint MAX_PLAYERS = 2;
        //private const uint MAX_SPECTATORS = 8;
        public PleaseResyncManager manager;
        public ConnectionAddress[] playerConnections;
        public ConnectionAddress[] spectatorConnections;
        public LineEdit PlayerID;
        public LineEdit SpectatorCount;

        //[Export] public Button ConnectGameButton;
        //[Export] public Button LocalGameButton;
        //[Export] public Button CloseGameButton;
        public Control ConnectionMenuObject;
        public Control ConnectedMenuObject;
        public CheckButton IsSpectatorMode;

        private Label Notice;
        private readonly List<string> Errors = new();

        private readonly List<string> Warnings = new();
        private uint LocalIndex;

        public override void _Ready()
        {
            Notice = new Label { Position = new Vector2(300, 23), MouseFilter = MouseFilterEnum.Ignore };
            AddChild(Notice);

            manager = GetTree().Root.GetNode<PleaseResyncManager>("Root/RollbackManager");
            ConnectionMenuObject = GetNode<Control>("Connection_Panel");
            ConnectedMenuObject = GetNode<Control>("Connected_Panel");
            PlayerID = ConnectionMenuObject.GetNode<LineEdit>("Player_Index");
            SpectatorCount = ConnectionMenuObject.GetNode<LineEdit>("Spectator_Count");
            IsSpectatorMode = ConnectionMenuObject.GetNode<CheckButton>("Spectator_Settings/Spectator_Toggle");

            playerConnections = new ConnectionAddress[manager.MaxPlayers];
            for (int i = 0; i < playerConnections.Length; i++)
            {
                string identity = "P" + (i + 1) + "_";

                playerConnections[i] = new ConnectionAddress(
                    ConnectionMenuObject.GetNode<LineEdit>(identity + "IP"),
                    ConnectionMenuObject.GetNode<LineEdit>(identity + "Port")
                );
            }

            spectatorConnections = new ConnectionAddress[manager.MaxSpectators];
            for (int i = 0; i < spectatorConnections.Length; i++)
            {
                string identity = "Spectator_Settings/S" + (i + 1) + "_";

                spectatorConnections[i] = new ConnectionAddress(
                    ConnectionMenuObject.GetNode<LineEdit>(identity + "IP"),
                    ConnectionMenuObject.GetNode<LineEdit>(identity + "Port")
                );
            }
        }
        
        private void OnButton_OnlinePlayPressed()
        {
            StartOnlineGame();
        }

        private void OnButton_OfflinePlayPressed()
        {
            StartLocalGame();
        }

        private void OnButton_ReplayPressed()
        {
            StartReplay();
        }

        private void OnButton_ClosePressed()
        {
            CloseGame();
        }

        private void StartOnlineGame()
        {
            Errors.Clear();
            Warnings.Clear();

            //Typed numbers are validated, never parsed blindly: letters, a minus sign or a
            //huge value used to throw here and kill the panel instead of saying what is wrong.
            uint finalPlayerID = 0;
            string playerText = PlayerID.Text.Trim();
            if (playerText.Length > 0 &&
                (!uint.TryParse(playerText, out finalPlayerID) || finalPlayerID >= manager.MaxPlayers))
            {
                Errors.Add($"Not started: Player Index must be a number from 0 to {manager.MaxPlayers - 1}.");
            }

            uint finalSpectatorCount = 0;
            string spectatorText = SpectatorCount.Text.Trim();
            uint spectatorLimit = (uint)System.Math.Min(manager.MaxSpectators, spectatorConnections.Length);
            if (spectatorText.Length > 0 &&
                (!uint.TryParse(spectatorText, out finalSpectatorCount) || finalSpectatorCount > spectatorLimit))
            {
                Errors.Add($"Not started: Spectator Count must be a number from 0 to {spectatorLimit}.");
            }

            if (Errors.Count > 0)
            {
                Notice.Text = string.Join("\n", Errors);
                return;
            }

            bool spectate = IsSpectatorMode.ButtonPressed;
            LocalIndex = finalPlayerID;
            string[] playerAddresses = CreateAddressesList(manager.MaxPlayers);
            ushort[] playerPorts = CreatePortsList(manager.MaxPlayers);
            string[] spectatorAddresses = CreateAddressesList(finalSpectatorCount, true);
            ushort[] spectatorPorts = CreatePortsList(finalSpectatorCount, true);

            Notice.Text = string.Join("\n", Errors.Count > 0 ? Errors : Warnings);
            if (Errors.Count > 0) return;

            manager.CreatePlayerConnections(playerAddresses, playerPorts);
            manager.CreateSpectatorConnections(spectatorAddresses, spectatorPorts);
            manager.OnlineGame(spectate, manager.MaxPlayers, finalSpectatorCount, finalPlayerID);
            ConnectionMenuObject.Visible = false;
            ConnectedMenuObject.Visible = true;
            GD.Print("Online game started.");
        }

        private void StartLocalGame()
        {
            manager.LocalGame(manager.MaxPlayers);
            ConnectionMenuObject.Visible = false;
            ConnectedMenuObject.Visible = true;
            GD.Print("Local game started.");
        }

        private void StartReplay()
        {
            manager.ReplayMode(manager.MaxPlayers);
            ConnectionMenuObject.Visible = false;
            ConnectedMenuObject.Visible = true;
            GD.Print("Executing replay...");
        }

        private void CloseGame()
        {
            manager.CloseGame();
            ConnectionMenuObject.Visible = true;
            ConnectedMenuObject.Visible = false;
            GD.Print("Game aborted.");
        }

        private string[] CreateAddressesList(uint length, bool isSpectator = false)
        {
            string[] temp = new string[length];
            ConnectionAddress[] fields = isSpectator ? spectatorConnections : playerConnections;
            for (int i = 0; i < temp.Length; ++i)
            {
                string address = fields[i].IPField.Text.Trim();
                temp[i] = address;

                //The local player's address is never used: the socket is opened by port only
                if (!isSpectator && i == LocalIndex) continue;

                bool valid = address.Split('.').Length == 4 && IPAddress.TryParse(address, out IPAddress parsed)
                    && parsed.AddressFamily == AddressFamily.InterNetwork;
                if (valid) continue;

                string name = (isSpectator ? "Spectator " : "Player ") + (i + 1);
                Errors.Add(address.Length == 0 ?
                    $"Not started: enter the IP address of {name}." :
                    $"Not started: \"{address}\" is not a valid IP address for {name}.");
            }

            return temp;
        }

        private ushort[] CreatePortsList(uint length, bool isSpectator = false)
        {
            ushort[] temp = new ushort[length];
            ConnectionAddress[] fields = isSpectator ? spectatorConnections : playerConnections;
            for (int i = 0; i < temp.Length; ++i)
            {
                string port = fields[i].PortField.Text.Trim();
                if (ushort.TryParse(port, out ushort value) && value > 0)
                {
                    temp[i] = value;
                    continue;
                }

                //Send the default itself, so a port typed on an earlier attempt is not reused
                string name = (isSpectator ? "Spectator " : "Player ") + (i + 1);
                int fallback = (isSpectator ? 8001 : 7001) + i;
                temp[i] = (ushort)fallback;
                Warnings.Add(port.Length == 0 ?
                    $"{name}: no port entered, using {fallback}." :
                    $"{name}: \"{port}\" is not a valid port, using {fallback}.");
            }

            return temp;
        }
    }

    [System.Serializable]
    public class ConnectionAddress
    {
        public LineEdit IPField;
        public LineEdit PortField;

        public ConnectionAddress(LineEdit _IP, LineEdit _Port)
        {
            IPField = _IP;
            PortField = _Port;
        }
    }
}

