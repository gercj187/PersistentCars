using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PersistentCars
{
    /// <summary>
    /// Fertige Texte einer Einstellung (Bezeichnung, "?"-Tooltip, Slider-Zeile). Werden beim Start und bei einem
    /// Sprachwechsel gebaut, Texte mit Live-Werten nur, wenn sich der Wert aendert. OnGUI liest nur noch.
    /// </summary>
    internal sealed class UiItem
    {
        private readonly string _key;
        private readonly Func<string, string> _tipText;
        private string _tip = "";
        private string _line;
        private int _a, _b, _c;
        private float _width = -1f;

        public string Label { get; private set; } = "";
        public GUIContent Help { get; private set; } = GUIContent.none;

        public UiItem(string key, Func<string, string> tipText = null)
        {
            _key = key;
            _tipText = tipText;
        }

        public void Build()
        {
            Label = Loc.T(_key);
            _tip = Loc.T(_key + "_tip");
            if (_tipText != null) _tip = _tipText(_tip);
            SetHelp("");
            _line = null;
            _width = -1f;
        }

        private void SetHelp(string live) =>
            Help = new GUIContent(" ?", $"<b>{Label}</b>\n{_tip}" + (live.Length > 0 ? "\n\n" + live : ""));

        /// <summary>Text der Slider-Zeile; b/c = weitere Werte, von denen die Anzeige abhaengt.</summary>
        public string Line(UiUnit unit, float value, int b = 0, int c = 0)
        {
            int a = Mathf.RoundToInt(value);
            if (_line != null && a == _a && b == _b && c == _c) return _line;
            _a = a; _b = b; _c = c;
            _width = -1f;
            switch (unit)
            {
                case UiUnit.OffAtZero: _line = a == 0 ? $"{Label}: 0 ({UiText.Off})" : $"{Label}: {a}"; break;
                case UiUnit.NoLimitAtZero: _line = a == 0 ? $"{Label}: 0 (∞)" : $"{Label}: {a}"; break;
                case UiUnit.Fps: _line = a == 0 ? $"{Label}: 0 ({UiText.Off})" : $"{Label}: {a} FPS"; break;
                case UiUnit.Meters: _line = $"   {Label}: {a} m"; break;
                case UiUnit.Penalty:
                    _line = $"   {Label}: {a} %";
                    SetHelp($"• 1 × −{a} %: $10,000 → {Money(100 - a)}\n• 2 × −{a} %: $10,000 → {Money(Math.Max(0, 100 - 2 * a))}");
                    break;
                case UiUnit.Mix:
                    int sum = a + b + c;   // Gewichte werden gegeneinander verrechnet
                    _line = sum <= 0 ? $"{Label}: {a} ({UiText.Off})" : $"{Label}: {a} → {Math.Round(100.0 * a / sum)} %";
                    break;
            }
            return _line;
        }

        private static string Money(int percent) => "$" + (100 * percent).ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>Breite des Texts im angegebenen Stil (einmal je Textaenderung gemessen).</summary>
        public float Width(string text, GUIStyle style)
        {
            if (_width < 0f) _width = style.CalcSize(new GUIContent(text)).x;
            return _width;
        }
    }

    internal enum UiUnit { OffAtZero, NoLimitAtZero, Fps, Meters, Penalty, Mix }

    /// <summary>Alle statischen Oberflaechentexte (Settings und Overlay).</summary>
    internal static class UiText
    {
        private static readonly List<UiItem> Items = new List<UiItem>();

        private static UiItem Item(string key, Func<string, string> tipText = null)
        {
            var item = new UiItem(key, tipText);
            Items.Add(item);
            return item;
        }

        // ---------------------------------------------------------- Settings
        public static readonly UiItem
            WorldInit = Item("world_init"), MaxJobs = Item("max_jobs"), PerPass = Item("per_pass"), InitCars = Item("init_cars"),
            MixShunt = Item("mix_shunt"), MixFh = Item("mix_fh"), MixLh = Item("mix_lh"), MinFps = Item("min_fps"),
            Bundle = Item("bundle"), DisableReservations = Item("disable_reservations"),
            AltToggle = Item("alt_toggle"), PenSame = Item("pen_same"), PenOther = Item("pen_other"),
            DebugToggle = Item("debug_toggle"),
            DebugLogs = Item("dbg_logs"),
            OwnLogFile = Item("dbg_logfile", tip => Loc.Format(tip, LogFile.FileName, LogFile.FilePath, LogFile.PreviousFileName)),
            ShowOverlay = Item("show_overlay"), Freeze = Item("dbg_freeze"), Throttle = Item("dbg_throttle"),
            DeepSleep = Item("deep_sleep"), DeepDist = Item("deep_dist"), Priority = Item("priority"),
            BtnStats = Item("btn_stats"), BtnProfile = Item("btn_profile"), BtnSpawn = Item("btn_spawn"),
            BtnResetInit = Item("btn_reset_init"), BtnRefill = Item("btn_refill"), BtnMinStock = Item("btn_minstock"), BtnHard = Item("btn_hard");

        public static string Conflict, ClientTitle, ClientText, HeaderJobs, HeaderDebug, Off = "", ProfileRunning, HardConfirm, HardRunning;
        private static string _spawned;
        private static int _spawnedCount = -1;
        private static string _spawnedText;

        // ---------------------------------------------------------- Overlay (Formattexte)
        public static string OvLowest, OvSlowest, OvInactive, OvClient, OvCars, OvJobs, OvDeep, OvScan, OvOn, OvPaused,
            OvWorldSpawn, OvPass, OvWorldSpawnDone, OvFreezeIn, OvDeleted, OvReservations;

        /// <summary>Beim Start und bei Loc.LanguageChanged.</summary>
        public static void Build()
        {
            Off = Loc.T("off");
            foreach (var item in Items) item.Build();

            Conflict = $"<color=red><b>{Loc.T("conflict")}</b></color>";
            ClientTitle = $"<b>{Loc.T("mp_client_title")}</b>";
            ClientText = Loc.T("mp_client_text");
            HeaderJobs = $"<b>{Loc.T("h_jobgen")}</b>";
            HeaderDebug = $"<b>{Loc.T("h_debug")}</b>";
            ProfileRunning = Loc.T("profile_running");
            HardConfirm = "!!! " + Loc.T("btn_hard_confirm") + " !!!";
            HardRunning = Loc.T("hard_running");
            _spawned = Loc.T("spawned_count");
            _spawnedCount = -1;

            OvLowest = Loc.T("ov_lowest");
            OvSlowest = Loc.T("ov_slowest");
            OvInactive = Loc.T("ov_inactive");
            OvClient = Loc.T("ov_mpclient");
            OvCars = Loc.T("ov_cars");
            OvJobs = Loc.T("ov_jobs");
            OvDeep = Loc.T("ov_deep");
            OvScan = Loc.T("ov_scan");
            OvOn = Loc.T("ov_on");
            OvPaused = Loc.T("ov_paused");
            OvWorldSpawn = Loc.T("ov_ws");
            OvPass = Loc.T("ov_pass");
            OvWorldSpawnDone = Loc.T("ov_ws_done");
            OvFreezeIn = Loc.T("ov_freeze_in");
            OvDeleted = Loc.T("ov_deleted");
            OvReservations = Loc.T("ov_res");
        }

        public static string Spawned(int count)
        {
            if (count != _spawnedCount)
            {
                _spawnedCount = count;
                _spawnedText = Loc.Format(_spawned, count);
            }
            return _spawnedText;
        }
    }
}
