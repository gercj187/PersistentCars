using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace PersistentCars
{
    /// <summary>
    /// Eigene Logdatei neben der Player.log: PersistentCars.log, die der vorigen Runde heisst PersistentCars-prev.log.
    /// Alle Meldungen stehen weiterhin auch in der Player.log.
    /// </summary>
    internal static class LogFile
    {
        public const string FileName = "PersistentCars.log";
        public const string PreviousFileName = "PersistentCars-prev.log";

        private static readonly object Sync = new object();
        private static StreamWriter _writer;
        private static bool _rotated, _failed;

        public static string FilePath { get; private set; } = "";

        /// <summary>Im Haupt-Thread aufrufen (Application.persistentDataPath).</summary>
        public static void Init() => FilePath = Path.GetFullPath(Path.Combine(Application.persistentDataPath, FileName));

        public static void Write(string level, string msg)
        {
            if (_failed || FilePath.Length == 0) return;
            if (Main.Settings == null || !Main.Settings.OwnLogFile) { Close(); return; }
            lock (Sync)
            {
                try
                {
                    if (_writer == null) Open();
                    _writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {msg}");
                }
                catch (Exception ex)
                {
                    _failed = true;   // nicht bei jeder Meldung erneut versuchen
                    Main.Mod?.Logger.Warning($"{FileName} can't be written: {ex.Message}");
                }
            }
        }

        private static void Open()
        {
            string path = FilePath;
            if (!_rotated)
            {
                _rotated = true;   // genau einmal pro Spielstart
                string prev = Path.Combine(Path.GetDirectoryName(path), PreviousFileName);
                if (File.Exists(path))
                {
                    if (File.Exists(prev)) File.Delete(prev);
                    File.Move(path, prev);
                }
            }
            _writer = new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false)) { AutoFlush = true };
        }

        public static void Close()
        {
            lock (Sync)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
    }
}
