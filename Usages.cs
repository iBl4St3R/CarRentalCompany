// Usages.cs
// Zastosowania aut (vision.md 6, rentals.md 2): ręczna tabela per model (decyzja użytkownika), długość wynajmu, przebieg na dobę
// i profil zużycia części na dobę wynajmu (rentals.md 4). Auto spoza tabeli: Daily + Tourism z ostrzeżeniem w logu.

using System;
using System.Collections.Generic;

namespace CarRentalCompany
{
    public enum Usage { Daily, Tourism, Cargo, Offroad, Ceremony }

    /// <summary>Brud (ułamek na dobę) i przebieg wg zastosowania. Zużycie części: WearChain (wear.md 4.4).</summary>
    public class WearProfile
    {
        public double Dust;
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
            Usage.Daily => new WearProfile { Dust = 0.05, KmPerDay = 60 },
            Usage.Tourism => new WearProfile { Dust = 0.08, KmPerDay = 320 },
            Usage.Cargo => new WearProfile { Dust = 0.10, KmPerDay = 90 },
            Usage.Offroad => new WearProfile { Dust = 0.35, KmPerDay = 70 },
            _ => new WearProfile { Dust = 0.02, KmPerDay = 40 },
        };

        /// <summary>Wartość wersji auta z gry (BlastCoreGameDataAPI). 0 = brak danych.</summary>
        public static int Value(string carId, int config)
        {
            try
            {
                if (BlastCoreOS.BlastCoreGameDataAPI.TryGetCar(carId, out var car) && car?.Versions != null)
                    foreach (var v in car.Versions) if (v.Index == config) return v.Value;
            }
            catch { }
            return 0;
        }

        // Stawki za doby (rentals.md 2.6): Medium = 1,92% wartości auta, min 64 (decyzja użytkownika 2026-12-02: przychód +60%, dawniej 1,2% i min 40).
        // Ustawienie "Rental rates" mnoży cenę bazową: Low x0,6 (prawie dawne stawki), High x1,5. Popyt zależy od procentu ceny na karcie, nie od kwoty.
        public const double PriceShare = 0.0192;
        public const long MinPrice = 64;
        private static readonly double[] RateMult = { 0.6, 1.0, 1.5 };
        public static double RateMultiplier => RateMult[Math.Max(0, Math.Min(2, CompanyStore.Data.RateLevel))];

        /// <summary>Cena bazowa za dobę wg wartości auta i ustawienia stawek.</summary>
        public static long BasePrice(string carId, int config) => (long)Math.Round(Math.Max(MinPrice, Value(carId, config) * PriceShare) * RateMultiplier);
    }
}
