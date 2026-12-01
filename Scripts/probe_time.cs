// Tylko odczyt: czas gry z TimeManager (do rozliczeń o 06:00).
var tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
if (tm == null) { Print("[probe] TimeManager not found"); return; }
var t = tm.GetCurrentTime();
var d = new DateTime(t.Ticks);
Print($"[probe] game time {d:yyyy-MM-dd HH:mm} ticks={t.Ticks} totalHours={(long)(t.Ticks / TimeSpan.TicksPerHour)}");
