// Marketing.cs
// Rozpoznawalność firmy (fame 0–100) i kampanie reklamowe (decyzja użytkownika 2026-11-30, rentals.md 8):
// reklamy to przełączniki, płatne od włączenia i potem codziennie o 06:00; fame rośnie z reklam i z poleceń (dobre opinie),
// spada z czasem i po złych opiniach. Popyt rośnie z fame (FameMult), obok reputacji (średnia ocen) i ceny.

using System;
using System.Collections.Generic;
using System.Linq;

namespace CarRentalCompany
{
    public class AdCampaign
    {
        public string Id = "", Name = "", Note = "";
        public long CostPerDay;
        public double FamePerDay;
    }

    public static class Marketing
    {
        public const double StartFame = 10;
        public const double DailyKeep = 0.985;   // co dzień zostaje 98,5% fame (ludzie zapominają)

        // Równowaga przy samej reklamie: FamePerDay / 0,015 (gazeta ok. 20, telewizja do 100).
        public static readonly AdCampaign[] Campaigns =
        {
            new AdCampaign { Id = "newspaper", Name = "Newspaper ads", Note = "local readers", CostPerDay = 150, FamePerDay = 0.3 },
            new AdCampaign { Id = "internet", Name = "Internet banners", Note = "websites and search", CostPerDay = 250, FamePerDay = 0.5 },
            new AdCampaign { Id = "billboards", Name = "City billboards", Note = "drivers see you every day", CostPerDay = 400, FamePerDay = 0.8 },
            new AdCampaign { Id = "radio", Name = "Radio spots", Note = "morning and evening shows", CostPerDay = 700, FamePerDay = 1.2 },
            new AdCampaign { Id = "tv", Name = "TV commercial", Note = "the whole region knows you", CostPerDay = 1500, FamePerDay = 2.0 },
        };

        private static CompanyData D => CompanyStore.Data;

        public static bool IsOn(string id) => D.Ads.Contains(id);

        /// <summary>Mnożnik popytu z rozpoznawalności: fame 0 = x0,4, 50 = x1,0, 100 = x1,6.</summary>
        public static double FameMult => 0.4 + Math.Max(0, Math.Min(100, D.Fame)) / 100.0 * 1.2;

        public static string FameWord => D.Fame < 15 ? "Almost nobody knows you" : D.Fame < 35 ? "Known in the neighbourhood" : D.Fame < 60 ? "Known in the city" : D.Fame < 85 ? "Popular" : "Everybody knows you";

        public static long DailyCost => Campaigns.Where(c => IsOn(c.Id)).Sum(c => c.CostPerDay);

        /// <summary>Włączenie płaci od razu za pierwszy dzień (z konta firmy), wyłączenie bez kosztów.</summary>
        public static string Toggle(string id)
        {
            var c = Campaigns.FirstOrDefault(a => a.Id == id);
            if (c == null) return "Unknown campaign.";
            if (IsOn(id))
            {
                D.Ads.Remove(id);
                if (!CompanyStore.Save()) { D.Ads.Add(id); return "Could not save company data."; }
                CarRentalPlugin.Log.Msg($"[CRC:ADS] {id} off");
                return "";
            }
            string err = Economy.Pay(c.CostPerDay, $"Advertising: {c.Name} (first day)");
            if (err != "") return err;
            D.Ads.Add(id);
            D.Fame = Math.Min(100, D.Fame + c.FamePerDay);
            if (!CompanyStore.Save()) CarRentalPlugin.Log.Warning("[CRC:ADS] save failed after enabling");
            CarRentalPlugin.Log.Msg($"[CRC:ADS] {id} on, fame {D.Fame:0.0}");
            return "";
        }

        /// <summary>Rozliczenie 06:00 (Economy.TickBilling): koszt reklam, przyrost fame z reklam, zapominanie.</summary>
        public static void DailyTick()
        {
            double gain = 0;
            foreach (var c in Campaigns.Where(a => IsOn(a.Id)))
            {
                D.Balance -= c.CostPerDay;
                Economy.Book($"Advertising: {c.Name}", -c.CostPerDay);
                gain += c.FamePerDay;
            }
            D.Fame = Math.Max(0, Math.Min(100, D.Fame * DailyKeep + gain));
        }

        /// <summary>Poczta pantoflowa: zadowoleni klienci polecają firmę, niezadowoleni odradzają.</summary>
        public static void OnReview(int stars)
        {
            double d = stars switch { 5 => 1.0, 4 => 0.5, 3 => 0.0, 2 => -1.0, _ => -2.0 };
            D.Fame = Math.Max(0, Math.Min(100, D.Fame + d));
        }
    }
}
