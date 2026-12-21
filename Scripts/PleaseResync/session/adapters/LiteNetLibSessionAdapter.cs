using System;
using System.Net;
using LiteNetLib;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Linq;
using MessagePack;

namespace PleaseResync
{
    public class LiteNetLibSessionAdapter : SessionAdapter, INetEventListener
    {
        private readonly Dictionary<uint, IPEndPoint> _remoteEndpoints = [];
        //Only one side dials. The other listens and accepts, which removes the race where both
        //dial at once and one dial fails against a socket that is not open yet.
        public bool ConnectOnAdd = true;
        //Surfaced instead of swallowed: a port we could not open, or a host we could not reach.
        public bool Bound { get; private set; }
        //The transport refuses anyone who is not the expected peer: wrong address, or a
        //connection whose code does not match. The code is optional, so this narrows the room
        //rather than making it private.
        public string RoomKey = "ok";
        public string Rejected { get; private set; } = "";
        //Dialling never gives up on its own: the other player may still be on the
        //select screen, or reloading for a rematch, long after any fixed attempt
        //budget would have run out. It stops when the match is running (the manager
        //calls StopRedialing), when the player leaves, or when the socket closes.
        public int ConnectAttempts { get; private set; }
        //Set by the manager once the match is running: a disconnect after that is a
        //lost peer to report, not a dial to retry under a frozen match.
        public bool ExpectPeer;
        public bool PeerLost { get; private set; }
        public bool HasConnectedPeer
        {
            get
            {
                List<NetPeer> peers = new List<NetPeer>();
                _netManager.GetConnectedPeers(peers);
                return peers.Count > 0;
            }
        }
        private const int ConnectRetryIntervalMS = 500;
        private readonly List<IPEndPoint> _pendingConnects = new();
        private long _nextConnectAttempt;

        private NetManager _netManager;
        private List<(uint size, uint deviceId, DeviceMessage message)> _messages;

        public LiteNetLibSessionAdapter(IPEndPoint endpoint)
        {
            _messages = new List<(uint size, uint deviceId, DeviceMessage message)>();
            _netManager = new NetManager(this);
            Bound = _netManager.Start(endpoint.Port);
            _netManager.ReuseAddress = true;
            _remoteEndpoints = new();
        }

        public LiteNetLibSessionAdapter(ushort localPort) : this(new IPEndPoint(IPAddress.Any, localPort))
        {
        }

        public LiteNetLibSessionAdapter(string localAddress, ushort localPort) : this(new IPEndPoint(IPAddress.Parse(localAddress), localPort))
        {
        }

        public uint SendTo(uint deviceId, DeviceMessage message)
        {
            var packet = MessagePackSerializer.Serialize(message);
            List<NetPeer> connectedPeers = new List<NetPeer>();
            _netManager.GetConnectedPeers(connectedPeers);
            foreach (var peer in connectedPeers)
            {
                if (peer.Port == _remoteEndpoints[deviceId].Port)
                {
                    peer.Send(packet, DeliveryMethod.Unreliable);
                    return (uint)packet.Length;
                }
            }
            return 0;
        }

        public List<(uint size, uint deviceId, DeviceMessage message)> ReceiveFrom()
        {
            _netManager.PollEvents();
            TryConnect();

            var copy = new List<(uint size, uint deviceId, DeviceMessage message)>(_messages);
            _messages.Clear();
            return copy;
        }

        public void AddRemote(uint deviceId, object remoteConfiguration)
        {
            if (remoteConfiguration is IPEndPoint remoteEndpoint)
            {
                _remoteEndpoints[deviceId] = remoteEndpoint;
                if (ConnectOnAdd)
                {
                    _pendingConnects.Add(remoteEndpoint);
                    TryConnect();
                }
                else
                {
                }
            }
            else
            {
                throw new Exception($"Remote configuration must be of type {typeof(IPEndPoint)}");
            }
        }

        //A guest who finishes character select before the host is listening, or who
        //reloads for a rematch before the host's new socket exists, keeps dialling
        //until the host arrives. The endpoint stays pending while connected too, so
        //a connection that drops before the match runs (the old match socket closing
        //under a rematch) is dialled again instead of stranding this side. LiteNetLib
        //itself retries an outgoing peer and then drops it; the next pass here starts
        //a fresh attempt, so the cycle repeats until StopRedialing or Close.
        private void TryConnect()
        {
            if (_pendingConnects.Count == 0) return;

            List<NetPeer> connectedPeers = new List<NetPeer>();
            _netManager.GetConnectedPeers(connectedPeers);

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (now < _nextConnectAttempt) return;
            _nextConnectAttempt = now + ConnectRetryIntervalMS;

            foreach (IPEndPoint endpoint in _pendingConnects)
            {
                if (connectedPeers.Any(peer => peer.Port == endpoint.Port &&
                        peer.Address.Equals(endpoint.Address)))
                    continue;
                ConnectAttempts++;
                _netManager.Connect(endpoint.Address.ToString(), endpoint.Port, RoomKey);
            }
        }

        //The match is running: a later disconnect is reported, not redialled.
        public void StopRedialing()
        {
            _pendingConnects.Clear();
        }

        private uint FindDeviceIdFromEndpoint(IPEndPoint endpoint)
        {
            return _remoteEndpoints.First(x => x.Value.Equals(endpoint)).Key;
        }

        public void Close()
        {
            _pendingConnects.Clear();
            _netManager.DisconnectAll();
            _netManager.Stop();
        }

        #region Netmanager events

        public void OnPeerConnected(NetPeer peer)
        {
        }

        public void OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            //Before the match runs this is just a dial that did not land (or the old
            //match socket closing); TryConnect handles it. After it runs, it is the
            //other player dropping, and the player must be told at once.
            if (ExpectPeer) PeerLost = true;
        }

        public void OnNetworkError(IPEndPoint endPoint, SocketError socketError)
        {
        }

        public void OnNetworkReceive(NetPeer peer, NetPacketReader NetReader, byte channel, DeliveryMethod deliveryMethod)
        {
            var packet = NetReader.GetRemainingBytes();
            var message = MessagePackSerializer.Deserialize<DeviceMessage>(packet);
            _messages.Add(((uint)packet.Length, FindDeviceIdFromEndpoint(peer), message));
        }

        public void OnNetworkReceiveUnconnected(IPEndPoint remoteEndPoint, NetPacketReader reader, UnconnectedMessageType messageType)
        {
        }

        public void OnNetworkLatencyUpdate(NetPeer peer, int latency)
        {
        }

        public void OnConnectionRequest(ConnectionRequest request)
        {
            //Only the peer we were told to expect gets in, and only with the shared code.
            bool expectedAddress = _remoteEndpoints.Count == 0 ||
                _remoteEndpoints.Values.Any(endpoint => endpoint.Address.Equals(request.RemoteEndPoint.Address));
            if (!expectedAddress)
            {
                Rejected = $"Refused {request.RemoteEndPoint}: not the expected peer";
                request.Reject();
                return;
            }
            string key = "";
            if (request.Data != null && request.Data.AvailableBytes > 0)
            {
                try { key = request.Data.GetString(); } catch (System.Exception) { key = ""; }
            }
            if (request.Data != null && key != RoomKey)
            {
                Rejected = $"Refused {request.RemoteEndPoint}: wrong room code";
                request.Reject();
                return;
            }
            request.Accept();
        }

        #endregion

        #region Remote Configuration

        public static IPEndPoint CreateRemoteConfig(IPEndPoint endpoint)
        {
            return endpoint;
        }

        public static IPEndPoint CreateRemoteConfig(string remoteAddress, ushort remotePort)
        {
            return new IPEndPoint(IPAddress.Parse(remoteAddress), remotePort);
        }

        public static IPEndPoint CreateRemoteConfig(IPAddress remoteAddress, ushort remotePort)
        {
            return new IPEndPoint(remoteAddress, remotePort);
        }

        #endregion
    }
}
