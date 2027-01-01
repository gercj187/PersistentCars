using System.Collections.Generic;
using DV.Logic.Job;
using MPAPI;
using MPAPI.Interfaces;
using MPAPI.Interfaces.Packets;
using MPAPI.Types;
using UnityEngine;

namespace PersistentCars.Multiplayer
{
    /// <summary>Einstieg: wird von der Haupt-DLL einmal aufgerufen, wenn der Multiplayer-Mod aktiv ist.</summary>
    public static class Entry
    {
        public static void Init()
        {
            var bridge = new Bridge();
            Mp.Register(bridge);
            bridge.Connect();
        }
    }

    /// <summary>Host -> alle Clients: "diese Tasks haben ab jetzt dieses Zielgleis".</summary>
    public class ClientBoundJobTrackPacket : IPacket
    {
        public string JobId { get; set; }
        public string TaskNetIds { get; set; }
        public string TrackId { get; set; }
    }

    /// <summary>Client -> Host: Anfrage (z. B. "TRASH" = ausliegenden Job wegwerfen).</summary>
    public class ServerBoundJobRequestPacket : IPacket
    {
        public string Kind { get; set; }
        public string JobId { get; set; }
        public string Data { get; set; }
    }

    internal sealed class Bridge : IMultiplayerBridge
    {
        private IServer _server;
        private IClient _client;

        // ------------------------------------------------------------------ Anmeldung

        public void Connect()
        {
            MultiplayerAPI.ServerStarted += OnServerStarted;
            MultiplayerAPI.ServerStopped += OnServerStopped;
            MultiplayerAPI.ClientStarted += OnClientStarted;
            MultiplayerAPI.ClientStopped += OnClientStopped;
            // laeuft schon etwas, sofort uebernehmen
            if (MultiplayerAPI.Server != null) OnServerStarted(MultiplayerAPI.Server);
            if (MultiplayerAPI.Client != null) OnClientStarted(MultiplayerAPI.Client);
        }

        private void OnServerStarted(IServer server)
        {
            if (server == null || ReferenceEquals(server, _server)) return;
            _server = server;
            server.RegisterPacket<ServerBoundJobRequestPacket>((p, sender) =>
                TrackSync.OnServerPacket(p?.Kind, p?.JobId, p?.Data, sender?.Username));
            server.OnPlayerReady += _ => TrackSync.OnPlayerReady();
        }

        private void OnServerStopped() => _server = null;

        private void OnClientStarted(IClient client)
        {
            if (client == null || ReferenceEquals(client, _client)) return;
            _client = client;
            client.RegisterPacket<ClientBoundJobTrackPacket>(p =>
            {
                // der Host hat ebenfalls einen lokalen Client - dort ist alles schon gesetzt
                if (p != null && IsClient) TrackSync.OnClientPacket(p.JobId, p.TaskNetIds, p.TrackId);
            });
        }

        private void OnClientStopped() => _client = null;

        public bool RegisterCompatibility(string modId)
        {
            var api = MultiplayerAPI.Instance;
            if (api == null) return false;
            api.SetModCompatibility(modId, MultiplayerCompatibility.All);
            return true;
        }

        // ------------------------------------------------------------------ Zustand

        public bool IsClient
        {
            get
            {
                var api = MultiplayerAPI.Instance;
                return api != null && MultiplayerAPI.Client != null && !api.IsHost;
            }
        }

        public bool IsServerRunning => MultiplayerAPI.Server != null;

        /// <summary>
        /// Eigene Rechnung statt nur server.AnyPlayerSqrMag: Clients wurden damit nicht als "in der Naehe" erkannt
        /// (Wagen beim Client blieben auf dem Host eingefroren, bis der Host selbst hinkam -> wildes Ruckeln).
        /// Die Position kann je nach Quelle mit oder ohne WorldMover-Verschiebung sein -> alle Varianten pruefen und die
        /// kleinste Entfernung nehmen (lieber einmal zu viel wach als eingefroren beim Spieler).
        /// </summary>
        public float NearestPlayerSqr(float x, float y, float z, bool clientsOnly)
        {
            var server = MultiplayerAPI.Server;
            float best = float.MaxValue;
            if (server == null) return best;

            var position = new Vector3(x, y, z);
            if (!clientsOnly)
            {
                var local = PlayerManager.PlayerTransform;
                if (local != null) best = (local.position - position).sqrMagnitude;
            }
            if (server.Players != null)
            {
                Vector3 shift = WorldOrigin.Shift();
                foreach (var p in server.Players)
                {
                    if (p == null || (clientsOnly && p.IsHost)) continue;
                    var d = p.Position - position;
                    best = Mathf.Min(best, Mathf.Min(d.sqrMagnitude, Mathf.Min((d + shift).sqrMagnitude, (d - shift).sqrMagnitude)));
                }
            }
            if (!clientsOnly)
            {
                try { best = Mathf.Min(best, server.AnyPlayerSqrMag(position)); } catch { }
            }
            return best;
        }

        public string NearestPlayerKey(float x, float y, float z)
        {
            var players = MultiplayerAPI.Server?.Players;
            if (players == null) return null;
            var position = new Vector3(x, y, z);
            IPlayer best = null;
            float bestSqr = float.MaxValue;
            foreach (var p in players)
            {
                if (p == null) continue;
                float d = (p.Position - position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = p; }
            }
            return best == null ? null : best.IsHost ? "host" : "mp:" + best.Username;
        }

        public string PlayerSummary()
        {
            var server = MultiplayerAPI.Server;
            if (server == null) return "";
            var parts = new List<string>();
            if (server.Players != null)
                foreach (var p in server.Players)
                    if (p != null) parts.Add($"{p.Username}{(p.IsHost ? "(host)" : "")} @{p.Position.x:0},{p.Position.z:0}");
            var lp = PlayerManager.PlayerTransform;
            string local = lp != null ? $" local @{lp.position.x:0},{lp.position.z:0}" : "";
            return $" MP players: {(parts.Count == 0 ? "none" : string.Join(", ", parts))};{local}";
        }

        // ------------------------------------------------------------------ Netz-IDs und Pakete

        public int TaskNetId(object task)
        {
            var api = MultiplayerAPI.Instance;
            return api != null && task is Task t && api.TryGetNetId<Task>(t, out ushort id) ? id : 0;
        }

        public object TaskFromNetId(int netId)
        {
            var api = MultiplayerAPI.Instance;
            return api != null && api.TryGetObjectFromNetId<Task>((ushort)netId, out var t) ? t : null;
        }

        public void Send(string jobId, string taskNetIds, string trackId)
        {
            MultiplayerAPI.Server?.SendPacketToAll(new ClientBoundJobTrackPacket
            {
                JobId = jobId,
                TaskNetIds = taskNetIds,
                TrackId = trackId
            }, true, true);
        }

        public void SendToServer(string kind, string jobId, string data)
        {
            MultiplayerAPI.Client?.SendPacketToServer(new ServerBoundJobRequestPacket
            {
                Kind = kind,
                JobId = jobId,
                Data = data
            }, true);
        }
    }
}
