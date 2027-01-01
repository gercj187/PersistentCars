using System;

namespace PersistentCars
{
    /// <summary>
    /// Job-Mix beim Erzeugen durch das Spiel (Weltspawn / Einmal-Spawn eines Bahnhofs): Vor JEDEM Generator-Versuch
    /// wird per Zufall nach den Gewichten aus den Settings entschieden, welcher Starttyp versucht wird
    /// (Rangieren = Beladen/Entladen, Gueterzug FH, Leerzug LH). Fuer diesen einen Versuch erlaubt das Regelwerk
    /// des Bahnhofs nur diesen Typ, danach wird es exakt zurueckgesetzt. Ist der Typ am Bahnhof nicht moeglich,
    /// wird nur unter den moeglichen Typen gewuerfelt. Klappt der Versuch nicht, wuerfelt der naechste neu.
    /// Alle drei Gewichte 0 = aus (Spiel entscheidet wie bisher).
    /// </summary>
    internal static class JobMix
    {
        public enum Kind { None, Shunting, FreightHaul, LogisticalHaul }

        /// <summary>Typ des gerade laufenden Generator-Versuchs (None = keine Vorgabe).</summary>
        public static Kind Current { get; private set; }

        public static bool Enabled
        {
            get
            {
                var s = Main.Settings;
                return s != null && (s.MixShunting + s.MixFreightHaul + s.MixLogisticalHaul) > 0;
            }
        }

        private static readonly Random Rng = new Random();
        private static StationProceduralJobsRuleset _rs;
        private static bool _load, _unload, _haul, _empty;

        /// <summary>Aus Capacity.GenerateJobChain_Prefix, wenn der Versuch stattfindet.</summary>
        public static void Begin(StationProceduralJobsController controller)
        {
            End();
            if (!Main.IsAuthority || !Enabled || controller == null) return;
            try
            {
                var rs = Reflect.Get<StationProceduralJobsRuleset>(controller, "generationRuleset") ?? controller.stationController?.proceduralJobsRuleset;
                if (rs == null) return;

                bool load = Reflect.Get<bool>(rs, "loadStartingJobSupported");
                bool unload = Reflect.Get<bool>(rs, "unloadStartingJobSupported");
                bool haul = Reflect.Get<bool>(rs, "haulStartingJobSupported");
                bool empty = Reflect.Get<bool>(rs, "emptyHaulStartingJobSupported");

                var s = Main.Settings;
                double ws = (load || unload) ? Math.Max(0, s.MixShunting) : 0;
                double wf = haul ? Math.Max(0, s.MixFreightHaul) : 0;
                double wl = empty ? Math.Max(0, s.MixLogisticalHaul) : 0;
                double sum = ws + wf + wl;
                if (sum <= 0) return;   // nichts davon moeglich -> Spiel entscheidet

                double r = Rng.NextDouble() * sum;
                var kind = r < ws ? Kind.Shunting : r < ws + wf ? Kind.FreightHaul : Kind.LogisticalHaul;

                _rs = rs; _load = load; _unload = unload; _haul = haul; _empty = empty;
                Reflect.Set(rs, "loadStartingJobSupported", kind == Kind.Shunting && load);
                Reflect.Set(rs, "unloadStartingJobSupported", kind == Kind.Shunting && unload);
                Reflect.Set(rs, "haulStartingJobSupported", kind == Kind.FreightHaul);
                Reflect.Set(rs, "emptyHaulStartingJobSupported", kind == Kind.LogisticalHaul);
                Current = kind;
            }
            catch (Exception ex)
            {
                Main.WarningOnce("jobmix", "Job mix could not be applied: " + ex.Message);
                End();
            }
        }

        /// <summary>
        /// Leere Wagen: Leerzug statt Beladen? Verhaeltnis Leerzug zu Rangieren aus dem Job-Mix
        /// (50/25/25 -> 1/3 Leerzug). Job-Mix aus -> nie.
        /// </summary>
        public static bool RollLogistical()
        {
            var s = Main.Settings;
            if (s == null) return false;
            double sh = Math.Max(0, s.MixShunting), lh = Math.Max(0, s.MixLogisticalHaul);
            if (sh + lh <= 0 || lh <= 0) return false;
            lock (Rng) return Rng.NextDouble() * (sh + lh) < lh;
        }

        /// <summary>Aus Capacity.GenerateJobChain_Postfix: Regelwerk exakt zuruecksetzen.</summary>
        public static void End()
        {
            if (_rs != null)
            {
                try
                {
                    Reflect.Set(_rs, "loadStartingJobSupported", _load);
                    Reflect.Set(_rs, "unloadStartingJobSupported", _unload);
                    Reflect.Set(_rs, "haulStartingJobSupported", _haul);
                    Reflect.Set(_rs, "emptyHaulStartingJobSupported", _empty);
                }
                catch { }
                _rs = null;
            }
            Current = Kind.None;
        }
    }
}
