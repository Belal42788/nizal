using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace SakugaEngine.Game
{
    //LAN room discovery: players join by a short code instead of typing IP addresses.
    //The host broadcasts an announcement on the local network; the joiner listens for its
    //code, learns the host address from the packet source, and answers with a join packet
    //so the host learns the joiner's address too (the rollback transport is symmetric:
    //each side connects to the other, so both need an address). The host acknowledges and
    //both proceed through the existing flow unchanged. Discovery lives outside the
    //simulation and the handshake, so the netplay protocol version does not change.
    //Same network or hotspot only: broadcast never leaves the local subnet, no server.
    public static class RoomDiscovery
    {
        public const int DiscoveryPort = 7003;
        public const int ProtocolVersion = 1;
        private const string Magic = "NIZAL";

        public enum PacketKind { Announce, Join, Ack }

        public struct Packet
        {
            public PacketKind Kind;
            public string RoomCode;
            public int GamePort;
        }

        public static byte[] Encode(PacketKind kind, string roomCode, int gamePort)
        {
            string tag = kind == PacketKind.Announce ? "ANN" : kind == PacketKind.Join ? "JOIN" : "ACK";
            string text = $"{Magic}{ProtocolVersion}|{tag}|{(roomCode ?? "").Trim()}|{gamePort}";
            return Encoding.UTF8.GetBytes(text);
        }

        //Strict on purpose: anything that is not exactly our packet is ignored, so other
        //traffic on the port cannot start a match or crash the lobby.
        public static bool TryDecode(byte[] data, out Packet packet)
        {
            packet = default;
            if (data == null || data.Length == 0 || data.Length > 128) return false;
            string text;
            try { text = Encoding.UTF8.GetString(data); }
            catch { return false; }
            string[] parts = text.Split('|');
            if (parts.Length != 4) return false;
            if (parts[0] != Magic + ProtocolVersion) return false;
            PacketKind kind;
            if (parts[1] == "ANN") kind = PacketKind.Announce;
            else if (parts[1] == "JOIN") kind = PacketKind.Join;
            else if (parts[1] == "ACK") kind = PacketKind.Ack;
            else return false;
            string code = parts[2].Trim();
            if (code.Length == 0 || code.Length > 32) return false;
            if (!int.TryParse(parts[3], out int port) || port < 1 || port > 65535) return false;
            packet = new Packet { Kind = kind, RoomCode = code, GamePort = port };
            return true;
        }

        public static bool CodeMatches(string packetCode, string wantedCode)
        {
            return string.Equals((packetCode ?? "").Trim(), (wantedCode ?? "").Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        public static string RandomCode()
        {
            return new Random().Next(0, 10000).ToString("D4");
        }
    }

    //One UDP socket for whichever role the lobby is in. Polled from the lobby's _Process,
    //never blocks, and Close() releases the port when leaving the screen or starting.
    public sealed class RoomDiscoverySocket : IDisposable
    {
        private UdpClient udp;

        //Optional diagnostic sink (Lobby wires it to GD.Print). Discovery failures are
        //otherwise invisible: a broadcast that never leaves the device looks exactly like
        //a room nobody is hosting, so sends and receives are logged with addresses.
        public Action<string> Log;

        public bool Open(out string error)
        {
            error = "";
            try
            {
                udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, RoomDiscovery.DiscoveryPort));
                udp.EnableBroadcast = true;
                udp.Client.Blocking = false;
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Close();
                return false;
            }
        }

        //Every address an announcement must go to. The limited broadcast
        //255.255.255.255 alone is not enough: on Linux it leaves through the
        //default-route interface only, and a network with no default route (a
        //hotspot subnet, a point-to-point link) drops it silently, so the room
        //is never heard. Each local interface's subnet broadcast (e.g.
        //192.168.1.255) routes over that interface's connected route, so send
        //to all of them plus the limited broadcast.
        public static List<IPAddress> BroadcastTargets()
        {
            var targets = new List<IPAddress> { IPAddress.Broadcast };
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (UnicastIPAddressInformation info in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        if (IPAddress.IsLoopback(info.Address)) continue;
                        byte[] ip = info.Address.GetAddressBytes();
                        byte[] mask = info.IPv4Mask.GetAddressBytes();
                        var broadcast = new byte[4];
                        for (int i = 0; i < 4; i++)
                            broadcast[i] = (byte)(ip[i] | ~mask[i]);
                        var target = new IPAddress(broadcast);
                        if (!targets.Contains(target)) targets.Add(target);
                    }
                }
            }
            catch { /* interface enumeration failed: limited broadcast still goes out */ }
            return targets;
        }

        public void Broadcast(byte[] data)
        {
            if (udp == null) return;
            foreach (IPAddress target in BroadcastTargets())
            {
                try
                {
                    udp.Send(data, data.Length,
                        new IPEndPoint(target, RoomDiscovery.DiscoveryPort));
                    Log?.Invoke($"DISCOVERY: announce sent to {target}:{RoomDiscovery.DiscoveryPort}");
                }
                catch (Exception e)
                {
                    Log?.Invoke($"DISCOVERY: announce to {target} failed: {e.Message}");
                }
            }
        }

        public void SendTo(byte[] data, string address)
        {
            if (udp == null) return;
            try
            {
                udp.Send(data, data.Length,
                    new IPEndPoint(IPAddress.Parse(address), RoomDiscovery.DiscoveryPort));
                Log?.Invoke($"DISCOVERY: packet sent to {address}:{RoomDiscovery.DiscoveryPort}");
            }
            catch (Exception e)
            {
                Log?.Invoke($"DISCOVERY: send to {address} failed: {e.Message}");
            }
        }

        //Returns false when nothing is waiting. Source address is the sender's IP, which is
        //the whole point: it is the address the other player never had to type.
        public bool TryReceive(out RoomDiscovery.Packet packet, out string sourceAddress)
        {
            packet = default;
            sourceAddress = "";
            if (udp == null) return false;
            try
            {
                if (udp.Available <= 0) return false;
                IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = udp.Receive(ref from);
                if (!RoomDiscovery.TryDecode(data, out packet))
                {
                    Log?.Invoke($"DISCOVERY: ignored undecodable packet from {from}");
                    return false;
                }
                sourceAddress = from.Address.ToString();
                Log?.Invoke($"DISCOVERY: received {packet.Kind} room {packet.RoomCode} from {from}");
                return true;
            }
            catch { return false; }
        }

        public void Close()
        {
            try { udp?.Close(); } catch { }
            udp = null;
        }

        public void Dispose() => Close();
    }
}
