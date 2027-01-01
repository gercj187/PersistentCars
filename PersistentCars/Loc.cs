using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using I2.Loc;
using Newtonsoft.Json.Linq;

namespace PersistentCars
{
    /// <summary>
    /// Uebersetzungen aus dem Ordner lang\ (eine JSON-Datei je Spielsprache). Es gilt immer die Spielsprache.
    /// Gewechselt wird nur ueber das I2-Event (Sprache im Spiel geaendert und gespeichert) - keine laufenden Abfragen.
    /// Fehlt ein Text oder eine Datei, wird Englisch verwendet. Log-Ausgaben bleiben absichtlich Englisch.
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Langs =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, string> _english = new Dictionary<string, string>();
        private static Dictionary<string, string> _current = new Dictionary<string, string>();
        private static bool _subscribed;

        /// <summary>Aktiver Sprachcode (Dateiname in lang\).</summary>
        public static string Code { get; private set; } = "";

        /// <summary>Feuert nur, wenn sich die Sprache wirklich geaendert hat.</summary>
        public static event Action LanguageChanged;

        public static void Init(string modPath)
        {
            LoadFiles(modPath);
            if (Langs.TryGetValue("en", out var en)) _english = en;
            else Main.Error("lang\\en.json is missing or broken - texts can't be shown. Please reinstall the mod.");
            _current = _english;
            Refresh();

            if (_subscribed) return;
            LocalizationManager.OnLocalizeEvent += Refresh;
            _subscribed = true;
        }

        public static void Shutdown()
        {
            if (!_subscribed) return;
            LocalizationManager.OnLocalizeEvent -= Refresh;
            _subscribed = false;
        }

        /// <summary>Nur aus dem I2-Event (und einmal in Init) - nie aus Update/OnGUI.</summary>
        private static void Refresh()
        {
            string code = ResolveCode();
            if (code == Code) return;   // nichts geaendert

            Code = code;
            _current = Langs.TryGetValue(code, out var dict) ? dict : _english;
            Main.Log("Language: " + code);
            LanguageChanged?.Invoke();
        }

        /// <summary>Uebersetzter Text zum Schluessel (reine Dictionary-Abfrage).</summary>
        public static string T(string key)
        {
            if (_current.TryGetValue(key, out var text)) return text;
            return _english.TryGetValue(key, out var en) ? en : key;
        }

        /// <summary>Uebersetzter Text mit Platzhaltern {0}, {1} ...</summary>
        public static string T(string key, params object[] args) => Format(T(key), args);

        /// <summary>Gecachten Text formatieren; eine falsch bearbeitete Sprachdatei darf nichts abbrechen.</summary>
        internal static string Format(string text, params object[] args)
        {
            try { return string.Format(text, args); }
            catch (FormatException) { return text; }
        }

        private static string ResolveCode()
        {
            string game = "";
            try { game = LocalizationManager.CurrentLanguageCode ?? ""; }
            catch { /* I2 noch nicht bereit - das Event kommt spaeter */ }
            return Map(game);
        }

        /// <summary>Spiel-Sprachcode -> Dateiname in lang\.</summary>
        private static string Map(string game)
        {
            string g = game.Trim().Replace('_', '-').ToLowerInvariant();
            if (g.Length < 2) return "en";
            if (g.StartsWith("zh")) return g.Contains("tw") || g.Contains("hant") || g.Contains("hk") ? "zh-TW" : "zh-CN";
            if (g.StartsWith("pt")) return g.Contains("br") ? "pt-BR" : "pt-PT";
            string two = g.Substring(0, 2);
            if (two == "nb" || two == "nn") two = "no";   // Norwegisch
            return Langs.ContainsKey(two) ? two : "en";
        }

        private static void LoadFiles(string modPath)
        {
            Langs.Clear();
            string dir = Path.Combine(modPath, "lang");
            if (!Directory.Exists(dir)) return;

            foreach (string file in Directory.GetFiles(dir, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file, new UTF8Encoding(false)).TrimStart('\uFEFF');
                    var dict = new Dictionary<string, string>();
                    foreach (var p in JObject.Parse(json).Properties()) dict[p.Name] = p.Value.ToString();
                    Langs[Path.GetFileNameWithoutExtension(file)] = dict;
                }
                catch (Exception ex)
                {
                    Main.Warning($"Language file {Path.GetFileName(file)} is broken, English is used instead: {ex.Message}");
                }
            }
        }
    }
}
