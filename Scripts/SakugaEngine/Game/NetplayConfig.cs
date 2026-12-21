namespace SakugaEngine.Game
{
    //The Lobby decides who this instance is and where the other player is; the rollback
    //manager reads it when the match scene starts, because the manager does not exist yet
    //on the lobby screen.
    public static class NetplayConfig
    {
        public static bool Configured;
        public static string[] Addresses = { "0.0.0.0", "0.0.0.0" };
        public static ushort[] Ports = { 7001, 7002 };
        //Shared secret both players type: the transport refuses a connection with a different code.
        public static string RoomCode = "";
        //Which match of this room this is: 0 from the lobby, +1 per agreed rematch.
        //It rides in the transport key, so a peer who reloads for the rematch first
        //cannot connect to the other side's still-open previous-match socket and then
        //get stranded when that socket closes. Both sides increment exactly once per
        //rematch, and coming back through the lobby resets it on both sides.
        public static int MatchEpoch;

        //Returns false when the address cannot be used. A blank or default address must not
        //quietly become loopback: that looks like a working join and is not one.
        public static bool Configure(int localPlayerID, string remoteAddress, string roomCode, out string error)
        {
            error = "";
            remoteAddress = (remoteAddress ?? "").Trim();
            if (remoteAddress.Length == 0)
            {
                error = "Enter the other player's address";
                return false;
            }
            if (!System.Net.IPAddress.TryParse(remoteAddress, out System.Net.IPAddress parsed))
            {
                error = $"'{remoteAddress}' is not an IP address";
                return false;
            }
            remoteAddress = parsed.ToString();
            //Ports are fixed by role, as the engine's rollback manager indexes them by device id.
            Ports[localPlayerID] = (ushort)(7001 + localPlayerID);
            int remote = 1 - localPlayerID;
            Ports[remote] = (ushort)(7001 + remote);
            Addresses[localPlayerID] = "0.0.0.0";
            Addresses[remote] = remoteAddress;
            RoomCode = (roomCode ?? "").Trim();
            MatchEpoch = 0;
            Configured = true;
            return true;
        }
    }
}
