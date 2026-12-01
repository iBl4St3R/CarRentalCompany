// Usages.cs
// Zastosowania aut (vision.md 6, rentals.md 2): ręczna tabela per model (decyzja użytkownika), długość wynajmu, przebieg na dobę
// i profil zużycia części na dobę wynajmu (rentals.md 4). Auto spoza tabeli: Daily + Tourism z ostrzeżeniem w logu.

using System;
using System.Collections.Generic;

namespace CarRentalCompany
{
    public enum Usage { Daily, Tourism, Cargo, Offroad, Ceremony }

    /// <summary>Zużycie na dobę wynajmu jako ułamek pełnego stanu (0.01 = 1%).</summary>
    public class WearProfile
    {
        public double Engine, FrontSusp, RearSusp, Tires, Brakes, Exhaust, Body, Interior, Dust;
        public int KmPerDay;
    }

    public static class Usages
    {
        public static readonly Usage[] All = { Usage.Daily, Usage.Tourism, Usage.Cargo, Usage.Offroad, Usage.Ceremony };

        public static string Name(Usage u) => u switch
        {
            Usage.Daily => "Daily",
            Usage.Tourism => "Tourism",
            Usage.Cargo => "Cargo",
            Usage.Offroad => "Off-road",
            _ => "Events",
        };

        public static string Description(Usage u) => u switch
        {
            Usage.Daily => "commuting, replacement car",
            Usage.Tourism => "trips and long routes",
            Usage.Cargo => "moving house, transport",
            Usage.Offroad => "off-road trips",
            _ => "weddings, funerals, parties: looks matter",
        };

        // vision.md 6, tabela aut demo (2026-11-30). Lacroix Modique R tylko Daily (czarna lista uroczystości).
        private static readonly Dictionary<string, Usage[]> Table = new Dictionary<string, Usage[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["car_boltnevada"] = new[] { Usage.Daily, Usage.Cargo, Usage.Offroad, Usage.Ceremony },
            ["car_dnbcensor"] = new[] { Usage.Daily, Usage.Cargo, Usage.Offroad, Usage.Ceremony },
            ["car_katagiritamagobp"] = new[] { Usage.Daily, Usage.Tourism, Usage.Ceremony },
            ["car_lacroixmodiquer"] = new[] { Usage.Daily },
            ["car_luxorstreamlinermk3"] = new[] { Usage.Daily, Usage.Tourism, Usage.Ceremony },
            ["car_mayenm5"] = new[] { Usage.Daily, Usage.Tourism, Usage.Ceremony },
            ["car_salemariesmk3"] = new[] { Usage.Daily, Usage.Tourism, Usage.Ceremony },
        };

        private static readonly HashSet<string> _warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static Usage[] Of(string carId)
        {
            if (carId != null && Table.TryGetValue(carId, out var u)) return u;
            if (carId != null && _warned.Add(carId)) CarRentalPlugin.Log.Warning($"[CRC:SIM] car '{carId}' is not in the usage table, using Daily + Tourism");
            return new[] { Usage.Daily, Usage.Tourism };
        }

        /// <summary>Długość wynajmu w dobach (vision.md 6): losowo z zakresu zastosowania.</summary>
        public static int RandomDays(Usage u, Random rnd) => u switch
        {
            Usage.Daily => rnd.Next(1, 4),
            Usage.Tourism => rnd.Next(3, 6),
            Usage.Cargo => 1,
            Usage.Offroad => rnd.Next(1, 4),
            _ => 1,
        };

        public static WearProfile Wear(Usage u) => u switch
        {
            Usage.Daily => new WearProfile { Engine = 0.004, FrontSusp = 0.004, RearSusp = 0.004, Tires = 0.005, Brakes = 0.005, Exhaust = 0.003, Body = 0.002, Interior = 0.010, Dust = 0.05, KmPerDay = 60 },
            Usage.Tourism => new WearProfile { Engine = 0.009, FrontSusp = 0.006, RearSusp = 0.006, Tires = 0.010, Brakes = 0.006, Exhaust = 0.004, Body = 0.003, Interior = 0.012, Dust = 0.08, KmPerDay = 320 },
            Usage.Cargo => new WearProfile { Engine = 0.006, FrontSusp = 0.005, RearSusp = 0.016, Tires = 0.008, Brakes = 0.012, Exhaust = 0.004, Body = 0.006, Interior = 0.015, Dust = 0.10, KmPerDay = 90 },
            Usage.Offroad => new WearProfile { Engine = 0.008, FrontSusp = 0.020, RearSusp = 0.020, Tires = 0.022, Brakes = 0.008, Exhaust = 0.016, Body = 0.010, Interior = 0.012, Dust = 0.35, KmPerDay = 70 },
            _ => new WearProfile { Engine = 0.002, FrontSusp = 0.002, RearSusp = 0.002, Tires = 0.002, Brakes = 0.002, Exhaust = 0.001, Body = 0.001, Interior = 0.005, Dust = 0.02, KmPerDay = 40 },
        };

        /// <summary>Cena bazowa za dobę (rentals.md 2.6): 1,2% wartości wersji auta z gry, min 40.</summary>
        public static long BasePrice(string carId, int config)
        {
            int value = 0;
            try
            {
                if (BlastCoreOS.BlastCoreGameDataAPI.TryGetCar(carId, out var car) && car?.Versions != null)
                    foreach (var v in car.Versions) if (v.Index == config) { value = v.Value; break; }
            }
            catch { }
            return Math.Max(40, (long)Math.Round(value * 0.012));
        }
    }
}
