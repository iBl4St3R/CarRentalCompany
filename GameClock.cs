// GameClock.cs
// Czas gry w pełnych godzinach od 0001-01-01 00:00 (TimeManager.GetCurrentTime().Ticks, BlastCoreOS GameInternals.md "Czas gry").
// -1 = TimeManager jeszcze nie istnieje (menu, ładowanie sceny): wtedy nie rozliczamy.

using System;

namespace CarRentalCompany
{
    public static class GameClock
    {
        private static Il2CppCMS.Core.TimeManagement.TimeManager _tm;

        public static long TotalHours
        {
            get
            {
                try
                {
                    if (_tm == null) _tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
                    if (_tm == null) return -1;
                    return _tm.GetCurrentTime().Ticks / TimeSpan.TicksPerHour;
                }
                catch { _tm = null; return -1; }
            }
        }

        /// <summary>Czas gry w pełnych minutach (-1 = brak TimeManagera).</summary>
        public static long TotalMinutes
        {
            get
            {
                try
                {
                    if (_tm == null) _tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
                    if (_tm == null) return -1;
                    return _tm.GetCurrentTime().Ticks / TimeSpan.TicksPerMinute;
                }
                catch { _tm = null; return -1; }
            }
        }

        public static string FormatMin(long min) => min < 0 ? "-" : $"Day {min / 1440 + 1}, {(min / 60) % 24:00}:{min % 60:00}";

        public static string Duration(int minutes) => minutes < 60 ? $"{minutes} min" : $"{minutes / 60}h {minutes % 60:00}m";

        /// <summary>Po zmianie sceny stary TimeManager nie istnieje.</summary>
        public static void Reset() => _tm = null;

        /// <summary>"Day 3, 14:00" dla historii operacji (dzień jak na pasku BlastCoreOS: pełne dni od startu + 1).</summary>
        public static string Format(long hour) => hour < 0 ? "-" : $"Day {hour / 24 + 1}, {hour % 24:00}:00";
    }
}
