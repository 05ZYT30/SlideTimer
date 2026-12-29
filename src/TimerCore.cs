using System;
using System.Collections.Generic;
using System.Globalization;

namespace SlideTimer {
    internal sealed class TimerGroup {
        public int Start, End, Seconds;
        public TimerGroup(int start, int end, int seconds) { Start = start; End = end; Seconds = seconds; }
    }
    internal sealed class TimerConfig {
        public List<TimerGroup> Groups = new List<TimerGroup>();
        public readonly List<int> Beeps = new List<int>();
        public void SetBeeps(string input) {
            var values = new List<int>();
            foreach (string token in input.Split(new[]{',','，','、',' ',';','；'}, StringSplitOptions.RemoveEmptyEntries)) {
                int value;
                if (!Int32.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value > 359999)
                    throw new FormatException();
                if (!values.Contains(value)) values.Add(value);
                if (values.Count > 32) throw new FormatException();
            }
            values.Sort(); values.Reverse();
            Beeps.Clear(); Beeps.AddRange(values);
        }
        public int Warning = 0; // red only on expiry by default
        public int FontSize = 24;
        public bool Dark = false;
        public void Validate(int slideCount) {
            if (Warning < 0 || Warning > 3600) throw new ArgumentException("Warning must be 0–3600 seconds.");
            if (FontSize < 16 || FontSize > 64) throw new ArgumentException("Font size must be 16–64.");
            if (Groups.Count > 100) throw new ArgumentException("At most 100 groups are supported.");
            Groups.Sort(delegate(TimerGroup a, TimerGroup b) { return a.Start.CompareTo(b.Start); });
            int last = 0;
            foreach (TimerGroup g in Groups) {
                if (g.Start < 1 || g.End < g.Start || g.End > slideCount) throw new ArgumentException("Invalid slide range: " + g.Start + "–" + g.End + ".");
                if (g.Start <= last) throw new ArgumentException("Timer groups cannot overlap (slide " + g.Start + ").");
                if (g.Seconds < 1 || g.Seconds > 359999) throw new ArgumentException("Duration must be 1 second–99:59:59.");
                last = g.End;
            }
        }
        public int GroupIndex(int slide) {
            for (int i = 0; i < Groups.Count; i++) if (slide >= Groups[i].Start && slide <= Groups[i].End) return i;
            return -1;
        }
        public string Metadata() { return "1," + Warning + "," + FontSize + "," + (Dark ? "1" : "0") + "," + Groups.Count; }
        public static TimerConfig Parse(string meta, Func<int,string> read) {
            TimerConfig c = new TimerConfig();
            if (String.IsNullOrWhiteSpace(meta)) return c;
            string[] a = meta.Split(',');
            if (a.Length != 5 || a[0] != "1" || (a[3] != "0" && a[3] != "1")) throw new FormatException("Unsupported timer settings.");
            c.Warning = Int32.Parse(a[1], CultureInfo.InvariantCulture);
            c.FontSize = Int32.Parse(a[2], CultureInfo.InvariantCulture);
            c.Dark = a[3] == "1";
            int n = Int32.Parse(a[4], CultureInfo.InvariantCulture);
            if (n < 0 || n > 100) throw new FormatException("Invalid timer group count.");
            for (int i = 0; i < n; i++) {
                string[] p = read(i).Split(',');
                if (p.Length != 3) throw new FormatException("Missing or invalid timer group.");
                c.Groups.Add(new TimerGroup(Int32.Parse(p[0], CultureInfo.InvariantCulture), Int32.Parse(p[1], CultureInfo.InvariantCulture), Int32.Parse(p[2], CultureInfo.InvariantCulture)));
            }
            return c;
        }
        public static string GroupValue(TimerGroup g) { return String.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", g.Start, g.End, g.Seconds); }
        public static bool TryDuration(string input, out int seconds) {
            seconds = 0; string[] a = (input ?? "").Trim().Split(':');
            int x, y, z;
            if (a.Length == 1 && Int32.TryParse(a[0], out x) && x > 0 && x <= 5999) { seconds = x * 60; return true; }
            if (a.Length == 2 && Int32.TryParse(a[0], out x) && Int32.TryParse(a[1], out y) && x >= 0 && x <= 5999 && y >= 0 && y < 60) { seconds = x * 60 + y; return seconds > 0; }
            if (a.Length == 3 && Int32.TryParse(a[0], out x) && Int32.TryParse(a[1], out y) && Int32.TryParse(a[2], out z) && x >= 0 && x <= 99 && y >= 0 && y < 60 && z >= 0 && z < 60) { seconds = x * 3600 + y * 60 + z; return seconds > 0; }
            return false;
        }
        public static string FormatTime(int seconds) { return seconds >= 3600 ? String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", seconds / 3600, seconds / 60 % 60, seconds % 60) : String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", seconds / 60, seconds % 60); }
    }
    internal sealed class Countdown {
        private int group = -1;
        private double entered;
        private int previous;
        public bool BeepDue { get; private set; }
        public void Reset() { group = -1; entered = 0; BeepDue = false; }
        // Clock is monotonic elapsed seconds; entering a new group restarts it.
        public int Update(TimerConfig config, int slide, double now) {
            int next = config.GroupIndex(slide);
            BeepDue = false;
            if (next != group) {
                group = next; entered = now;
                if (group >= 0) previous = config.Groups[group].Seconds + 1;
            }
            if (group < 0) return -1;
            int left = Math.Max(0, config.Groups[group].Seconds - (int)Math.Floor(Math.Max(0, now - entered)));
            // Coalesce missed thresholds into one sound after a delayed UI tick.
            foreach (int point in config.Beeps)
                if (left <= point && point < previous) { BeepDue = true; break; }
            previous = left;
            return left;
        }
    }
}
