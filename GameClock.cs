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

        // Data jak w kalendarzu gry, "04.02.0001 08:30" (decyzja użytkownika 2026-12-03, wcześniej "Day 35, 08:30"). Czas gry liczy się od 0001-01-01.
        private const string DateFmt = "dd.MM.yyyy HH:mm";

        public static string FormatMin(long min) => min < 0 ? "-" : new DateTime(min * TimeSpan.TicksPerMinute).ToString(DateFmt, System.Globalization.CultureInfo.InvariantCulture);

        public static string Duration(int minutes) => minutes < 60 ? $"{minutes} min" : $"{minutes / 60}h {minutes % 60:00}m";

        /// <summary>Po zmianie sceny stary TimeManager nie istnieje.</summary>
        public static void Reset() => _tm = null;

        /// <summary>"03.01.0001 14:00" dla historii operacji (godzina gry).</summary>
        public static string Format(long hour) => hour < 0 ? "-" : FormatMin(hour * 60);
    }
}
