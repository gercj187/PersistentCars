using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace PersistentCars
{
    /// <summary>
    /// Schnittstelle zur Zusatz-DLL "PersistentCars.Multiplayer.dll". Nur dort stehen Typen aus MultiplayerAPI, damit
    /// die Haupt-DLL auch ohne Multiplayer-Mod fehlerfrei laedt.
    /// </summary>
    public interface IMultiplayerBridge
    {
        /// <summary>Mit einem fremden Host verbunden?</summary>
        bool IsClient { get; }

        /// <summary>Laeuft hier gerade ein Multiplayer-Server (wir sind Host)?</summary>
        bool IsServerRunning { get; }

        /// <summary>Mod beim Multiplayer als "bei allen noetig" anmelden; false = API noch nicht bereit.</summary>
        bool RegisterCompatibility(string modId);

        /// <summary>Quadrierte Entfernung zum naechsten MP-Spieler (MaxValue = keiner, auch ohne laufenden Server).</summary>
        float NearestPlayerSqr(float x, float y, float z, bool clientsOnly);

        /// <summary>"host" / "mp:Name" des naechsten Spielers, sonst null.</summary>
        string NearestPlayerKey(float x, float y, float z);

        /// <summary>Namen und Positionen der bekannten Spieler fuers Log.</summary>
        string PlayerSummary();

        int TaskNetId(object task);
        object TaskFromNetId(int netId);

        /// <summary>Host: an alle Clients senden.</summary>
        void Send(string jobId, string taskNetIds, string trackId);

        /// <summary>Client: Anfrage an den Host (z. B. "TRASH" = ausliegenden Job wegwerfen).</summary>
        void SendToServer(string kind, string jobId, string data);
    }

    /// <summary>
    /// Weiche Multiplayer-Anbindung ueber <see cref="IMultiplayerBridge"/>. Die Zusatz-DLL wird nur geladen, wenn der
    /// Multiplayer-Mod aktiv ist. Ohne Multiplayer laeuft die Mod normal.
    /// </summary>
    public static class Mp
    {
        private const string BridgeFile = "PersistentCars.Multiplayer.dll";
        private const string BridgeEntry = "PersistentCars.Multiplayer.Entry";

        private static bool _checked;
        private static bool _detected;
        private static bool _compatRegistered;
        private static float _nextCompatTry;

        internal static IMultiplayerBridge Bridge { get; private set; }

        /// <summary>Wird von der Zusatz-DLL aufgerufen (Entry.Init).</summary>
        public static void Register(IMultiplayerBridge bridge) => Bridge = bridge;

        private static bool Detected
        {
            get
            {
                if (!_checked)
                {
                    _checked = true;
                    _detected = Detect();
                    if (_detected) LoadBridge();
                }
                return _detected;
            }
        }

        /// <summary>Multiplayer-Mod aktiv und Zusatz-DLL geladen.</summary>
        internal static bool Available => Detected && Bridge != null;

        /// <summary>Genau ein Versuch pro Spielstart.</summary>
        private static void LoadBridge()
        {
            try
            {
                var asm = Assembly.LoadFrom(Path.Combine(Main.Mod.Path, BridgeFile));
                asm.GetType(BridgeEntry, true).GetMethod("Init").Invoke(null, null);
                Main.Log("[MP] " + BridgeFile + " loaded.");
            }
            catch (Exception ex)
            {
                Bridge = null;
                Main.Error($"[MP] Loading {BridgeFile} failed: {(ex.InnerException ?? ex).Message} - " +
                           "PersistentCars stays passive while the Multiplayer mod is active. Please reinstall the mod.");
            }
        }

        private static bool Detect()
        {
            try
            {
                var mp = UnityModManager.FindMod("Multiplayer");
                if (mp == null || !mp.Enabled) return false;
                return AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "MultiplayerAPI");
            }
            catch
            {
                return false;
            }
        }

        /// <summary>True, wenn wir als MP-Client mit einem fremden Host verbunden sind.</summary>
        internal static bool IsClient
        {
            get
            {
                if (!Detected) return false;
                if (Bridge == null) return true;   // unklar, wer Host ist -> Welt nicht anfassen
                try { return Bridge.IsClient; }
                catch { return false; }
            }
        }

        internal static bool CanModifyWorld => !IsClient;

        /// <summary>
        /// Quadrierte Entfernung zum naechsten Spieler. Im MP-Host werden ALLE Spieler beruecksichtigt
        /// (Host + Clients), sonst nur der lokale Spieler. float.MaxValue = kein Spieler bekannt.
        /// </summary>
        internal static float NearestPlayerSqrDistance(Vector3 position)
        {
            if (Available)
            {
                try
                {
                    float d = Bridge.NearestPlayerSqr(position.x, position.y, position.z, false);
                    if (d < float.MaxValue) return d;
                }
                catch
                {
                    // ignorieren, Fallback auf lokalen Spieler
                }
            }

            var pt = PlayerManager.PlayerTransform;
            return pt == null ? float.MaxValue : (position - pt.position).sqrMagnitude;
        }

        /// <summary>
        /// Quadrierte Entfernung zum naechsten MP-Client (ohne Host). Ohne Multiplayer / ohne Clients: MaxValue.
        /// </summary>
        internal static float NearestClientSqrDistance(Vector3 position)
        {
            if (!Available || IsClient) return float.MaxValue;
            try { return Bridge.NearestPlayerSqr(position.x, position.y, position.z, true); }
            catch { return float.MaxValue; }
        }

        /// <summary>Fuers Freezer-Log: welche MP-Spieler der Host kennt (Name + Position), sonst leer.</summary>
        internal static string PlayerSummary()
        {
            if (!Available || IsClient) return "";
            try { return Bridge.PlayerSummary(); }
            catch { return ""; }
        }

        /// <summary>Kennung des Spielers, der am naechsten an einer Position steht (MP-Host), sonst null.</summary>
        internal static string NearestPlayerKey(Vector3 position)
        {
            if (!Available) return null;
            try { return Bridge.NearestPlayerKey(position.x, position.y, position.z); }
            catch { return null; }
        }

        /// <summary>Host: neues Zielgleis an alle Clients schicken. Ohne MP: nichts zu tun.</summary>
        internal static void SendJobTrack(DV.Logic.Job.Job job, System.Collections.Generic.IEnumerable<DV.Logic.Job.Task> tasks, DV.Logic.Job.Track track)
            => TrackSync.Send(job, tasks, track);

        /// <summary>Abholgleis (startingTrack) an die Clients - gleicher Kanal, Gleis-ID mit Praefix "S:".</summary>
        internal static void SendJobStartTrack(DV.Logic.Job.Job job, System.Collections.Generic.IEnumerable<DV.Logic.Job.Task> tasks, DV.Logic.Job.Track track)
            => TrackSync.Send(job, tasks, track, "startingTrack");

        internal static ushort TaskNetId(DV.Logic.Job.Task task)
        {
            if (!Available || task == null) return 0;
            try { return (ushort)Bridge.TaskNetId(task); }
            catch { return 0; }
        }

        internal static DV.Logic.Job.Task TaskFromNetId(ushort netId)
        {
            if (!Available || netId == 0) return null;
            try { return Bridge.TaskFromNetId(netId) as DV.Logic.Job.Task; }
            catch { return null; }
        }

        internal static void TryRegisterCompatibility(string modId)
        {
            if (_compatRegistered || !Available) return;
            if (Time.realtimeSinceStartup < _nextCompatTry) return;
            _nextCompatTry = Time.realtimeSinceStartup + 5f;

            try
            {
                if (Bridge.RegisterCompatibility(modId))
                {
                    _compatRegistered = true;
                    Main.Log("Multiplayer compatibility registered (All).");
                }
            }
            catch (Exception ex)
            {
                _compatRegistered = true; // nicht endlos erneut versuchen
                Main.Warning("Could not register multiplayer compatibility: " + ex.Message);
            }
        }
    }

    /// <summary>Ursprungsverschiebung der Welt (WorldMover.currentMove) - ohne MP-Abhaengigkeit.</summary>
    public static class WorldOrigin
    {
        private static System.Reflection.MemberInfo _shiftMember;
        private static bool _shiftLooked;

        /// <summary>WorldMover.currentMove (Ursprungsverschiebung der Welt) per Reflection, sonst 0.</summary>
        public static Vector3 Shift()
        {
            try
            {
                if (!_shiftLooked)
                {
                    _shiftLooked = true;
                    Type t = null;
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        t = asm.GetType("WorldMover", false) ?? asm.GetType("DV.WorldMover", false);
                        if (t != null) break;
                    }
                    const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                    _shiftMember = (System.Reflection.MemberInfo)t?.GetField("currentMove", f) ?? t?.GetProperty("currentMove", f);
                }
                object v = _shiftMember is System.Reflection.FieldInfo fi ? fi.GetValue(null)
                         : _shiftMember is System.Reflection.PropertyInfo pi ? pi.GetValue(null, null) : null;
                return v is Vector3 vec ? vec : Vector3.zero;
            }
            catch { return Vector3.zero; }
        }
    }
}
