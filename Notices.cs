// Notices.cs
// Powiadomienia przez BlastCoreOS: mail po założeniu firmy (BlastCoreMailAPI) i zwroty aut w kalendarzu (BlastCoreCalendarAPI,
// ustawienie moda CalendarEvents, domyślnie wyłączone). Oba API wywoływane w osobnych metodach w try/catch: starszy BlastCoreOS bez nich
// rzuci przy kompilacji JIT tej metody, a wyjątek łapie wołający (wzór OXLSite.RegisterCalendar).

using System;
using System.Collections.Generic;
using System.Linq;

namespace CarRentalCompany
{
    public static class Notices
    {
        public const string SenderId = "carrental";
        private static bool _mailRegistered, _calendarRegistered;

        private static void RegisterSender()
        {
            if (_mailRegistered) return;
            string name = CompanyStore.Data.Founded ? CompanyStore.Data.Name : "Car Rental";
            BlastCoreOS.BlastCoreMailAPI.RegisterSender(SenderId, name, "office@carrental.com", "#1F5FAE", "", "", "");
            _mailRegistered = true;
        }

        /// <summary>Mail powitalny z datą założenia (decyzja użytkownika 2026-11-30: na razie tylko ten jeden).</summary>
        public static void FoundedMail()
        {
            try { SendFounded(); }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:MAIL] founded mail failed: {ex.Message}"); }
        }

        private static void SendFounded()
        {
            _mailRegistered = false;   // nazwa nadawcy = nazwa firmy
            RegisterSender();
            var d = CompanyStore.Data;
            string body = $"[b]Welcome to {d.Name}![/b]\n\nYour car rental company was founded on {GameClock.FormatMin(d.FoundedMin)}.\nThe business license (${FleetService.LicensePrice:N0}) is paid.\n\nNext steps:\n- register cars from your garage parking (rental cars and at least 1 work car),\n- hire at least 2 drivers,\n- move money to the company account in Finance.\n\nManage everything at carrental.com.";
            BlastCoreOS.BlastCoreMailAPI.Send(SenderId, $"{d.Name}: company founded", body, true, "carrental-founded-" + d.FoundedMin, "");
            CarRentalPlugin.Log.Msg("[CRC:MAIL] founded mail sent");
        }

        public static void RegisterCalendar()
        {
            if (_calendarRegistered) return;
            try { RegisterCalendarCore(); _calendarRegistered = true; }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAL] calendar not available (BlastCoreOS too old?): {ex.Message}"); _calendarRegistered = true; }
        }

        private static void RegisterCalendarCore() => BlastCoreOS.BlastCoreCalendarAPI.RegisterDeliveryProvider(SenderId, Returns);

        // Zwroty aut jako "przesyłki" w kalendarzu: termin = koniec wynajmu, "arrived" = czeka na odbiór. Szybko, bez dysku (wymóg API).
        private static IEnumerable<BlastCoreOS.BlastCoreCalendarExternalDelivery> Returns(DateTime now)
        {
            var list = new List<BlastCoreOS.BlastCoreCalendarExternalDelivery>();
            if (!CompanyStore.Ready || !CompanyStore.Data.Founded || !CompanyStore.Data.CalendarEvents) return list;
            foreach (var car in CompanyStore.Data.Cars)
            {
                var r = car.Rental;
                if (r == null || r.EndMin < 0) continue;
                if (car.State != FleetState.Rented && car.State != FleetState.WaitingPickup) continue;
                list.Add(new BlastCoreOS.BlastCoreCalendarExternalDelivery
                {
                    Id = $"crc-{car.Id}-{r.OrderedMin}",
                    At = new DateTime(r.EndMin * TimeSpan.TicksPerMinute),
                    Sender = CompanyStore.Data.Name,
                    Title = $"{car.Name} {car.PlateShown} returns",
                    Items = new[] { $"Customer: {r.Customer}", $"{Usages.Name(r.Usage)}, {r.Days} day(s)" },
                    Arrived = car.State == FleetState.WaitingPickup,
                });
            }
            return list;
        }
    }
}
