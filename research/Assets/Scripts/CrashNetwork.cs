using System;
using kcp2k;
using Mirror;
using UnityEngine;

namespace LastDescent
{
    public struct SalvagePacket : NetworkMessage
    {
        public byte Part;
        public bool Install;
    }

    public struct CampPacket : NetworkMessage
    {
        public byte Installed;
        public byte Reserved;
        public sbyte ReplyPart;
        public bool Accepted;
    }

    public struct PartnerPacket : NetworkMessage
    {
        public Vector3 Position;
        public float Yaw;
        public sbyte Carrying;
    }

    public sealed class CrashNetwork : MonoBehaviour
    {
        public const ushort Port = 7777;
        public Action<CampPacket> OnCamp;
        public Action<PartnerPacket> OnPartner;
        public Action OnPartnerLeft;
        public string Status { get; private set; }
        public bool Ready => host || NetworkClient.isConnected;

        readonly int[] owners = { -1,-1,-1,-1 };
        KcpTransport transport;
        NetworkConnectionToClient guest;
        bool host;
        bool running;
        int installed;
        float nextPose;

        public void Open(bool asHost, string address)
        {
            host = asHost;
            transport = gameObject.AddComponent<KcpTransport>();
            transport.Port = Port;
            Transport.active = transport;
            try
            {
                if (host)
                {
                    NetworkServer.Listen(1);
                    NetworkServer.RegisterHandler<SalvagePacket>(ReceiveSalvage,false);
                    NetworkServer.RegisterHandler<PartnerPacket>(ReceivePartner,false);
                    NetworkServer.OnConnectedEvent += Join;
                    NetworkServer.OnDisconnectedEvent += Leave;
                    Status = "Сессия открыта · UDP 7777";
                }
                else
                {
                    Status = "Подключение к " + address;
                    NetworkClient.OnConnectedEvent += Connected;
                    NetworkClient.OnDisconnectedEvent += Disconnected;
                    NetworkClient.Connect(address);
                    NetworkClient.RegisterHandler<CampPacket>(ReceiveCamp,false);
                    NetworkClient.RegisterHandler<PartnerPacket>(ReceiveGuestPose,false);
                }
                running = true;
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                Close();
                Status = "Не удалось открыть сессию · проверьте адрес и порт";
                host = false;
            }
        }

        void Join(NetworkConnectionToClient connection)
        {
            guest = connection;
            Status = "Напарник подключён";
            connection.Send(State(-1,false),Channels.Reliable);
        }

        void Leave(NetworkConnectionToClient connection)
        {
            if (connection != guest) return;
            for (int i = 0; i < owners.Length; i++)
                if (owners[i] == connection.connectionId) owners[i] = -1;
            guest = null;
            OnCamp?.Invoke(State(-1,false));
            Status = "Напарник вышел · UDP 7777";
            OnPartnerLeft?.Invoke();
        }

        void Connected() => Status = "Подключено · общая сборка";
        void Disconnected()
        {
            Status = "Связь потеряна · Esc для выхода";
            OnPartnerLeft?.Invoke();
        }

        public void Request(SledPartKind kind, bool install)
        {
            var packet = new SalvagePacket { Part = (byte)kind, Install = install };
            if (host)
                Resolve(packet,0,null);
            else if (NetworkClient.isConnected)
                NetworkClient.Send(packet,Channels.Reliable);
        }

        void ReceiveSalvage(NetworkConnectionToClient connection, SalvagePacket packet)
        {
            if (connection == guest) Resolve(packet,connection.connectionId,connection);
        }

        void Resolve(SalvagePacket packet, int id, NetworkConnectionToClient requester)
        {
            int part = packet.Part;
            if (part >= owners.Length) return;
            int bit = 1 << part;
            bool accepted = (installed & bit) == 0 && (packet.Install
                ? owners[part] == id : owners[part] == -1 && Array.IndexOf(owners,id) < 0);
            if (accepted)
            {
                owners[part] = packet.Install ? -1 : id;
                if (packet.Install) installed |= bit;
            }
            OnCamp?.Invoke(State(id == 0 ? part : -1, accepted && id == 0));
            guest?.Send(State(requester == guest ? part : -1,accepted && requester == guest),Channels.Reliable);
        }

        CampPacket State(int reply, bool accepted)
        {
            int reserved = 0;
            for (int i = 0; i < owners.Length; i++)
                if (owners[i] != -1) reserved |= 1 << i;
            return new CampPacket
            {
                Installed = (byte)installed, Reserved = (byte)reserved,
                ReplyPart = (sbyte)reply, Accepted = accepted
            };
        }

        void ReceiveCamp(CampPacket packet) => OnCamp?.Invoke(packet);
        void ReceiveGuestPose(PartnerPacket packet) => OnPartner?.Invoke(packet);
        void ReceivePartner(NetworkConnectionToClient connection, PartnerPacket packet)
        {
            if (connection == guest && packet.Position.sqrMagnitude < 2600) OnPartner?.Invoke(packet);
        }

        public void SharePose(Transform player, SledPart part)
        {
            if (!running || !Ready || Time.unscaledTime < nextPose) return;
            nextPose = Time.unscaledTime + .075f;
            var packet = new PartnerPacket
            {
                Position = player.position,
                Yaw = player.eulerAngles.y,
                Carrying = part == null ? (sbyte)-1 : (sbyte)part.Kind
            };
            if (host) guest?.Send(packet,Channels.Unreliable);
            else NetworkClient.Send(packet,Channels.Unreliable);
        }

        void Close()
        {
            running = false;
            if (host)
            {
                NetworkServer.OnConnectedEvent -= Join;
                NetworkServer.OnDisconnectedEvent -= Leave;
                NetworkServer.Shutdown();
            }
            else
            {
                NetworkClient.OnConnectedEvent -= Connected;
                NetworkClient.OnDisconnectedEvent -= Disconnected;
                NetworkClient.Shutdown();
            }
            if (Transport.active == transport) Transport.active = null;
        }

        void OnDestroy()
        {
            if (running) Close();
        }
    }
}
