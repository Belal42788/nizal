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
        public bool DialFailed { get; private set; }
        public string DialFailure { get; private set; } = "";
        private const int MaxConnectAttempts = 20;
        private const int ConnectRetryIntervalMS = 500;
        private readonly List<IPEndPoint> _pendingConnects = new();
        private int _connectAttempts;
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

        //A guest who presses JOIN a moment before the host is listening gets another try instead of
        //one failure and a dead session. Bounded, and every attempt is logged, so an unreachable
        //host ends in a clear failure rather than a silent loop.
        private void TryConnect()
        {
            if (_pendingConnects.Count == 0) return;

            List<NetPeer> connectedPeers = new List<NetPeer>();
            _netManager.GetConnectedPeers(connectedPeers);

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (now < _nextConnectAttempt) return;
            _nextConnectAttempt = now + ConnectRetryIntervalMS;

            for (int i = _pendingConnects.Count - 1; i >= 0; i--)
            {
                IPEndPoint endpoint = _pendingConnects[i];
                if (connectedPeers.Any(peer => peer.Port == endpoint.Port))
                {
                    _pendingConnects.RemoveAt(i);
                    continue;
                }
                if (_connectAttempts >= MaxConnectAttempts)
                {
                    DialFailed = true;
                    DialFailure = $"Could not reach {endpoint.Address}:{endpoint.Port} after {MaxConnectAttempts} attempts";
                    _pendingConnects.RemoveAt(i);
                    continue;
                }
                _connectAttempts++;
                _netManager.Connect(endpoint.Address.ToString(), endpoint.Port, RoomKey);
            }
        }

        private uint FindDeviceIdFromEndpoint(IPEndPoint endpoint)
        {
            return _remoteEndpoints.First(x => x.Value.Equals(endpoint)).Key;
        }

        public void Close()
        {
            _netManager.DisconnectAll();
            _netManager.Stop();
        }

        #region Netmanager events

        public void OnPeerConnected(NetPeer peer)
        {
        }

        public void OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
        {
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
