using System;
using UnityEngine;
using UnityModManagerNet;

namespace PersistentCars
{
    public class Settings : UnityModManager.ModSettings
    {
        // ---------------------------------------------------------- Persistenz
        public bool NeverDeleteCars = true;
        public bool OneTimeStationSpawn = true;
        public bool KeepJobsAvailable = true;
        public bool IgnoreLicensesForGeneration = true;
        public bool UseInboundFallback = true;
        public bool FreezeKinematic = false;           // alt: zusaetzlich Rigidbodies kinematisch
        public bool PauseBrakesOfFrozenTrains = false;  // Bremsen bleiben als einzige Simulation aktiv
        public bool LhArriveOnInbound = true;
        public bool DeferReservationToAcceptance = false;   // false = Vanilla: Gleise werden schon bei der Erzeugung reserviert
        public bool DisableTrackReservations = false;
        public bool AssignTrackOnAcceptance = true;
        public bool KeepInboundTracksEmpty = true;
        public bool SlopeHandbrakes = true;
        public float SpawnClearanceMeters = 6f;
        public int MaxJobsPerStation = 12;     // 0 = kein Limit
        public int ExtraWorldSpawnPasses = 0;  // weitere Durchlaeufe nach den regulaeren (fest 0)
        public int MinFpsWorldSpawn = 30;
        public int MinCarsPerType = 20;
        public int InitialMaxCarsPerJob = 5;   // erster Spawn: hoechstens so viele Wagen je Job (0 = Bahnhofsregel)
        // Job-Mix beim Erzeugen durch das Spiel: Gewichte je Versuch (alle 0 = aus)
        public int MixShunting = 50;
        public int MixFreightHaul = 25;
        public int MixLogisticalHaul = 25;        // Mindestbestand je ladbarem Wagentyp beim Weltspawn (0 = aus)      // Weltspawn stoppt, sobald die FPS darunter fallen (0 = aus)
        public int JobsPerPass = 1;            // Weltspawn reihum: max. neue Jobketten pro Bahnhof und Durchlauf (0 = aus)
        public bool ReserveFirstLinkOnly = true; // nur erstes Glied einer Kette sofort reservieren
        public float StationFillLimitPercent = 100f;   // max. Anteil der Gueter-Gleise (Anzahl), die beim Erzeugen Wagen bekommen

        // ---------------------------------------------------------- Ausweichgleise
        public bool AlternativeTracks = true;
        public float PenaltySameGroup = 5f;    // Prozent pro abweichendem Ziel
        public float PenaltyOtherGroup = 10f;  // Prozent pro abweichendem Ziel

        // ---------------------------------------------------------- Einfrieren
        public bool FreezeEnabled = true;
        public float FreezeDistance = 1200f;   // ab hier darf eine stehende Garnitur physikalisch schlafen
        public float WakeDistance = 700f;      // hier wacht die Physik garniturweise auf
        public float ScanInterval = 2f;        // kurze Reaktionszeit bei der Annaeherung
        public bool WakeNearMovingTrains = true;
        public float MovingTrainWakeDistance = 700f;
        public bool FreezeLevel2 = false;      // aggressives Abschalten von Wagen-Skripten ist physikalisch unsicher
        public bool DeepSleep = true;          // Darstellung, Ladung, Audio und Partikel schlafender Wagen aus
        public float DeepSleepDistance = 1000f; // Darstellung/Ladung vor der Physik stufenweise aufwecken
        public bool DeepSleepBogies = false;
        public bool ThrottleTrainsOptimizer = true;   // Debug: Vanilla-TrainsOptimizer ab 300 Wagen gedrosselt   // Debug/experimentell: im Tiefschlaf auch die Drehgestelle (Bogie) abschalten
        public string ProtectedComponentNames = "TrainCar,Bogie,Coupler,Networked,Track,Brake";

        // ---------------------------------------------------------- Debug / Test
        public bool ShowOverlay = true;
        public bool PerfLog = false;
        public bool InitializeWorldOncePerSave = true;   // Weltspawn einmal pro Spielstand (Merker im Spielstand)
        public float FreezeDelayAfterWorldSpawn = 60f;
        public bool AwakeDuringWorldSpawn = false;   // nur fuer den FPS-Vergleichstest
        public bool DebugIgnoreDistance = false;
        public string PriorityStations = "IMW,IME,MB,MFMB,HMB";
        public bool DebugMode = false;         // Schalter unten rechts - zeigt Debug-Bereich und Overlay
        public bool DebugLogs = true;          // aus = nur Warnungen und Fehler
        public bool OwnLogFile = true;         // zusaetzlich PersistentCars.log neben der Player.log
        public int SettingsVersion = 0;        // fuer einmalige Umstellung alter Einstellungsdateien

        public override void Save(UnityModManager.ModEntry modEntry) => Save(this, modEntry);

        /// <summary>
        /// Ausgeblendete Optionen haben feste Werte - egal was in einer alten Einstellungsdatei steht.
        /// </summary>
        private void EnforceFixedValues()
        {
            if (SettingsVersion < 2)
            {
                // einmalige Umstellung auf die neuen Standardwerte (v0.05.24)
                if (MaxJobsPerStation <= 0) MaxJobsPerStation = 8;
                PriorityStations = "IMW,IME,MB,MFMB,HMB";
                ShowOverlay = true;
                SettingsVersion = 2;
            }
            if (SettingsVersion < 3)
            {
                // einmalige Umstellung (v1.00.10): 12 Jobs je Bahnhof, Tiefschlaf an (1500 m)
                if (MaxJobsPerStation == 8) MaxJobsPerStation = 12;
                DeepSleep = true;
                DeepSleepDistance = 1500f;
                SettingsVersion = 3;
            }
            DeepSleep = true;
            DeepSleepBogies = false;

            NeverDeleteCars = true;                 // Kern der Mod
            OneTimeStationSpawn = true;
            KeepJobsAvailable = true;
            IgnoreLicensesForGeneration = true;
            LhArriveOnInbound = true;
            UseInboundFallback = false;   // Ankunft immer I - O nur beim Ausweichen mit Abzug
            ReserveFirstLinkOnly = true;
            KeepInboundTracksEmpty = true;
            SlopeHandbrakes = true;
            SpawnClearanceMeters = 6f;
            ExtraWorldSpawnPasses = 0;              // keine Zusatz-Durchlaeufe
            DeferReservationToAcceptance = false;   // experimentell -> aus
            StationFillLimitPercent = 100f;         // experimentell -> aus

            // FreezeEnabled: Debug-Schalter (zum Eingrenzen von MP-Problemen), Standard an
            FreezeDistance = 1200f;
            WakeDistance = 700f;
            ScanInterval = 2f;
            WakeNearMovingTrains = true;
            MovingTrainWakeDistance = 700f;
            PauseBrakesOfFrozenTrains = false;
            FreezeKinematic = false;                // alte Methode -> aus
            FreezeLevel2 = false;
            DeepSleepBogies = false;
            ProtectedComponentNames = "TrainCar,Bogie,Coupler,Networked,Track,Brake";

            PerfLog = false;
            AwakeDuringWorldSpawn = false;
            DebugIgnoreDistance = false;
        }

        public void Sanitize()
        {
            EnforceFixedValues();
            FreezeDistance = Mathf.Clamp(FreezeDistance, 200f, 10000f);
            WakeDistance = Mathf.Clamp(WakeDistance, 100f, FreezeDistance - 50f);
            ScanInterval = Mathf.Clamp(ScanInterval, 0.5f, 30f);
            MovingTrainWakeDistance = Mathf.Clamp(MovingTrainWakeDistance, 50f, 2000f);
            DeepSleepDistance = Mathf.Clamp(DeepSleepDistance, 700f, 5000f);
            FreezeDelayAfterWorldSpawn = Mathf.Clamp(FreezeDelayAfterWorldSpawn, 60f, 300f);
            if (ProtectedComponentNames == null) ProtectedComponentNames = "";
            if (PriorityStations == null) PriorityStations = "";
            StationFillLimitPercent = Mathf.Clamp(StationFillLimitPercent, 10f, 100f);
            MaxJobsPerStation = Mathf.Clamp(MaxJobsPerStation, 0, 20);
            MinFpsWorldSpawn = Mathf.Clamp(MinFpsWorldSpawn, 0, 90);
            MinCarsPerType = Mathf.Clamp(MinCarsPerType, 0, 50);
            InitialMaxCarsPerJob = Mathf.Clamp(InitialMaxCarsPerJob, 0, 20);
            MixShunting = Mathf.Clamp(MixShunting, 0, 100);
            MixFreightHaul = Mathf.Clamp(MixFreightHaul, 0, 100);
            MixLogisticalHaul = Mathf.Clamp(MixLogisticalHaul, 0, 100);
            ExtraWorldSpawnPasses = Mathf.Clamp(ExtraWorldSpawnPasses, 0, 10);
            JobsPerPass = Mathf.Clamp(JobsPerPass, 0, 5);
            PenaltySameGroup = Mathf.Clamp(PenaltySameGroup, 0f, 50f);
            PenaltyOtherGroup = Mathf.Clamp(PenaltyOtherGroup, 0f, 50f);
            SpawnClearanceMeters = Mathf.Clamp(SpawnClearanceMeters, 2f, 20f);
        }

        // ------------------------------------------------------------------ GUI
        // Alle Texte kommen fertig aus UiText - hier wird nichts uebersetzt.

        public void Draw()
        {
            CaptureArea();
            DrawContent();
            DrawTooltip();
            // Slider-Spalte: breitester Text dieses Durchlaufs gilt im naechsten Frame fuer alle Slider
            if (Event.current.type == EventType.Repaint) { _sliderColumn = _sliderColumnNext; _sliderColumnNext = 0f; }
        }

        private void DrawContent()
        {
            if (Main.ConflictWithPersistentJobs)
            {
                GUILayout.Label(UiText.Conflict);
                return;
            }

            // Clients: alles kommt vom Host. Nur die Log-Optionen sind rein lokal.
            if (Mp.IsClient)
            {
                GUILayout.Label(UiText.ClientTitle);
                GUILayout.Label(UiText.ClientText);
                if (DebugMode)
                {
                    Header(UiText.HeaderDebug);
                    DrawLogOptions();
                }
                DrawDebugSwitch();
                return;
            }

            Header(UiText.HeaderJobs);
            InitializeWorldOncePerSave = Toggle(InitializeWorldOncePerSave, UiText.WorldInit);
            MaxJobsPerStation = IntSlider(UiText.MaxJobs, UiText.MaxJobs.Line(UiUnit.NoLimitAtZero, MaxJobsPerStation), MaxJobsPerStation, 20);
            JobsPerPass = IntSlider(UiText.PerPass, UiText.PerPass.Line(UiUnit.OffAtZero, JobsPerPass), JobsPerPass, 5);
            InitialMaxCarsPerJob = IntSlider(UiText.InitCars, UiText.InitCars.Line(UiUnit.OffAtZero, InitialMaxCarsPerJob), InitialMaxCarsPerJob, 20);
            MixShunting = IntSlider(UiText.MixShunt, UiText.MixShunt.Line(UiUnit.Mix, MixShunting, MixFreightHaul, MixLogisticalHaul), MixShunting, 100);
            MixFreightHaul = IntSlider(UiText.MixFh, UiText.MixFh.Line(UiUnit.Mix, MixFreightHaul, MixShunting, MixLogisticalHaul), MixFreightHaul, 100);
            MixLogisticalHaul = IntSlider(UiText.MixLh, UiText.MixLh.Line(UiUnit.Mix, MixLogisticalHaul, MixShunting, MixFreightHaul), MixLogisticalHaul, 100);
            MinFpsWorldSpawn = IntSlider(UiText.MinFps, UiText.MinFps.Line(UiUnit.Fps, MinFpsWorldSpawn), MinFpsWorldSpawn, 90);
            AssignTrackOnAcceptance = Toggle(AssignTrackOnAcceptance, UiText.Bundle);
            DisableTrackReservations = Toggle(DisableTrackReservations, UiText.DisableReservations);

            GUILayout.Space(5);
            AlternativeTracks = Toggle(AlternativeTracks, UiText.AltToggle);
            if (AlternativeTracks)
            {
                PenaltySameGroup = Slider(UiText.PenSame, UiText.PenSame.Line(UiUnit.Penalty, PenaltySameGroup), PenaltySameGroup, 0f, 50f);
                PenaltyOtherGroup = Slider(UiText.PenOther, UiText.PenOther.Line(UiUnit.Penalty, PenaltyOtherGroup), PenaltyOtherGroup, 0f, 50f);
            }

            if (DebugMode) DrawDebug();
            DrawDebugSwitch();
        }

        /// <summary>Debug-Hauptschalter ganz unten rechts.</summary>
        private void DrawDebugSwitch()
        {
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            DebugMode = GUILayout.Toggle(DebugMode, "", GUILayout.Width(20));
            if (GUILayout.Button(UiText.DebugToggle.Label, GUI.skin.label)) DebugMode = !DebugMode;
            Help(UiText.DebugToggle);
            GUILayout.EndHorizontal();
        }

        private void DrawLogOptions()
        {
            DebugLogs = Toggle(DebugLogs, UiText.DebugLogs);
            OwnLogFile = Toggle(OwnLogFile, UiText.OwnLogFile);
        }

        private void DrawDebug()
        {
            Header(UiText.HeaderDebug);
            DrawLogOptions();
            ShowOverlay = Toggle(ShowOverlay, UiText.ShowOverlay);
            FreezeEnabled = Toggle(FreezeEnabled, UiText.Freeze);
            ThrottleTrainsOptimizer = Toggle(ThrottleTrainsOptimizer, UiText.Throttle);
            DeepSleep = Toggle(DeepSleep, UiText.DeepSleep);
            if (DeepSleep)
                DeepSleepDistance = Slider(UiText.DeepDist, UiText.DeepDist.Line(UiUnit.Meters, DeepSleepDistance), DeepSleepDistance, 700f, 5000f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(UiText.Priority.Label, GUILayout.ExpandWidth(false));
            Help(UiText.Priority);
            PriorityStations = GUILayout.TextField(PriorityStations, GUILayout.Width(250));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            // Buttons untereinander, Breite nach Text (nichts abgeschnitten)
            if (DebugButton(UiText.BtnStats)) Runtime.Freezer?.LogComponentStatistics();
            if (DebugButton(UiText.BtnProfile, CpuProfiler.Running ? UiText.ProfileRunning : null) && !CpuProfiler.Running) CpuProfiler.Start();
            if (DebugButton(UiText.BtnSpawn)) Runtime.Spawner?.StartWorldSpawn(false);
            if (DebugButton(UiText.BtnResetInit)) WorldInit.ResetFlagAndRespawn();
            if (DebugButton(UiText.BtnRefill)) JobRefill.Start();
            if (DebugButton(UiText.BtnMinStock) && !MinStock.Running && Runtime.Spawner != null)
                Runtime.Spawner.StartCoroutine(MinStock.Fill(Math.Max(1, MinCarsPerType)));

            // TOTAL RESET mit Sicherheitsabfrage (zweimal klicken innerhalb von 5 s)
            bool armed = Time.realtimeSinceStartup < _hardArmedUntil;
            if (DebugButton(UiText.BtnHard, WorldInit.HardResetRunning ? UiText.HardRunning : armed ? UiText.HardConfirm : null) && !WorldInit.HardResetRunning)
            {
                if (armed) { _hardArmedUntil = 0f; WorldInit.HardReset(); }
                else _hardArmedUntil = Time.realtimeSinceStartup + 5f;
            }

            GUILayout.Label(UiText.Spawned(SpawnRegistry.Count));
        }

        [NonSerialized] private float _hardArmedUntil;
        private static float _sliderColumn, _sliderColumnNext;

        /// <summary>Ein Debug-Button pro Zeile, so breit wie sein normaler Text, "?" dahinter.</summary>
        private static bool DebugButton(UiItem item, string stateText = null)
        {
            GUILayout.BeginHorizontal();
            float width = Mathf.Max(320f, item.Width(item.Label, GUI.skin.button) + 30f);
            bool clicked = GUILayout.Button(stateText ?? item.Label, GUILayout.Width(width));
            Help(item);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return clicked;
        }

        private static void Header(string text)
        {
            GUILayout.Space(10);
            GUILayout.Label(text);
        }

        private static int IntSlider(UiItem item, string line, int value, int max) => Mathf.RoundToInt(Slider(item, line, value, 0f, max));

        private static float Slider(UiItem item, string line, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(line, GUILayout.ExpandWidth(false));
            Help(item);
            // alle Slider buendig in einer Spalte direkt hinter dem laengsten Text (statt am rechten Rand)
            float w = item.Width(line, GUI.skin.label);
            _sliderColumnNext = Mathf.Max(_sliderColumnNext, w);
            GUILayout.Space(Mathf.Max(0f, _sliderColumn - w) + 12f);
            float v = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(250));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return Mathf.Round(v);
        }

        private static bool Toggle(bool value, UiItem item)
        {
            GUILayout.BeginHorizontal();
            bool v = GUILayout.Toggle(value, "", GUILayout.Width(20));
            // Text als eigenes Label: im Toggle-Stil von UMM werden Unterlaengen (g, j, p) abgeschnitten
            if (GUILayout.Button(item.Label, GUI.skin.label, GUILayout.ExpandWidth(false))) v = !v;
            Help(item);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return v;
        }

        /// <summary>Gelbes, fettes " ?" direkt hinter der Bezeichnung.</summary>
        private static void Help(UiItem item)
        {
            if (_helpStyle == null)
            {
                _helpStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                _helpStyle.normal.textColor = new Color(1f, 0.8f, 0.3f);
            }
            GUILayout.Label(item.Help, _helpStyle, GUILayout.ExpandWidth(false));
        }

        private static GUIStyle _helpStyle;

        // ------------------------------------------------------------------ Tooltip (gezeichnet von TooltipOverlay)

        private static Rect _areaScreen;
        private static bool _windowLooked;
        private static object _ummUi;
        private static System.Reflection.FieldInfo _ummWindowRect;

        /// <summary>Erster Aufruf in Draw: Lage und Breite des Settings-Bereichs merken.</summary>
        private static void CaptureArea()
        {
            Rect r = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            Vector2 tl = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));
            _areaScreen = new Rect(tl.x, tl.y, r.width, 0f);
        }

        /// <summary>Fensterrechteck des Mod Managers, sonst ganzer Bildschirm.</summary>
        private static Rect UmmWindow()
        {
            if (!_windowLooked)
            {
                _windowLooked = true;
                const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                                                         System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                var t = typeof(UnityModManager.UI);
                _ummWindowRect = t.GetField("mWindowRect", f);
                _ummUi = t.GetProperty("Instance", f)?.GetValue(null, null);
            }
            if (_ummUi != null && _ummWindowRect?.GetValue(_ummUi) is Rect w && w.width > 10f && w.height > 10f) return w;
            float sx = Mathf.Abs(GUI.matrix.m00) > 0.0001f ? GUI.matrix.m00 : 1f;
            float sy = Mathf.Abs(GUI.matrix.m11) > 0.0001f ? GUI.matrix.m11 : 1f;
            return new Rect(0f, 0f, Screen.width / sx, Screen.height / sy);
        }

        /// <summary>Letzter Aufruf in Draw: Tooltip ans Overlay geben und leeren (sonst zeigt UMM ihn doppelt).</summary>
        private static void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint) return;
            string tip = GUI.tooltip;
            GUI.tooltip = "";
            if (string.IsNullOrEmpty(tip)) return;

            Rect win = UmmWindow();
            float xMin = Mathf.Max(_areaScreen.xMin, win.xMin), xMax = Mathf.Min(_areaScreen.xMax, win.xMax);
            if (_areaScreen.width <= 10f || xMax - xMin < 200f) { xMin = win.xMin; xMax = win.xMax; }
            TooltipOverlay.Show(tip, GUIUtility.GUIToScreenPoint(Event.current.mousePosition),
                new Rect(xMin, win.yMin, xMax - xMin, win.height), GUI.matrix, GUI.skin);
        }
    }
}
