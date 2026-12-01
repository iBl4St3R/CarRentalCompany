// CarBridge.cs
// Wszystko, co dotyka aut w scenie gry (Docs/Research/CarStorage.md): lista aut na parkingu, tablice, zapis stanu auta do tekstu
// (CarSaveData + MemoryPack gry), usunięcie ze sceny i wczytanie z danych na wolne miejsce. Każde wywołanie gry w try/catch z logiem.

using System;
using System.Collections;
using System.Collections.Generic;
using Il2CppCMS.Core.Car;
using Il2CppCMS.SaveSystem.Containers.Car;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace CarRentalCompany
{
    public class SceneCar
    {
        public CarLoader Loader;
        public ulong Uid;
        public string CarId = "";
        public string Name = "";
        public string FrontPlate = "";
        public string RearPlate = "";
        public bool HasFront, HasRear;
        public bool OnParking;
    }

    public static class CarBridge
    {
        /// <summary>Tablica do porównań: wielkie litery, bez spacji i myślników ("w3f 1x1t" = "W3F1X1T").</summary>
        public static string NormalizePlate(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s.Trim().ToUpperInvariant()) if (c != ' ' && c != '-') sb.Append(c);
            return sb.ToString();
        }

        /// <summary>Ładna nazwa auta z danych gry (BlastCoreGameDataAPI), w razie braku identyfikator gry.</summary>
        public static string CarName(string carId)
        {
            try { if (BlastCoreOS.BlastCoreGameDataAPI.TryGetCar(carId, out var car) && car != null && !string.IsNullOrEmpty(car.Name)) return car.Name; }
            catch { }
            return carId ?? "";
        }

        /// <summary>Auta w scenie (z CarID). OnParking = gra widzi auto na parkingu garażu (vision.md 3.1: jedyny warunek miejsca).</summary>
        public static List<SceneCar> SceneCars()
        {
            var list = new List<SceneCar>();
            Il2CppCMS.Garage.CarLoaderPlaces places = null;
            try { places = Il2CppCMS.Garage.CarLoaderPlaces.Get(); } catch { }
            foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>())
            {
                try
                {
                    if (cl == null || string.IsNullOrWhiteSpace(cl.CarID)) continue;
                    var sc = new SceneCar { Loader = cl, Uid = cl.CarUID, CarId = cl.CarID, Name = CarName(cl.CarID) };
                    try { var f = cl.FrontLicensePlate; sc.HasFront = f != null && f.HasNumber(); sc.FrontPlate = f?.Number ?? ""; } catch { }
                    try { var r = cl.RearLicensePlate; sc.HasRear = r != null && r.HasNumber(); sc.RearPlate = r?.Number ?? ""; } catch { }
                    try { sc.OnParking = places != null && places.CarIsOnGarageParkingPlace(cl, false); } catch { }
                    list.Add(sc);
                }
                catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAR] scene car read failed: {ex.Message}"); }
            }
            return list;
        }

        public static SceneCar FindInScene(ulong uid) => SceneCars().Find(c => c.Uid == uid);

        // ── Zapis stanu auta do tekstu i z powrotem (CarStorage.md 2) ─────────────────

        public static string Serialize(CarSaveData sd)
        {
            var bytes = Il2CppMemoryPack.MemoryPackSerializer.Serialize(Il2CppType.Of<CarSaveData>(), sd, null);
            var managed = new byte[bytes.Length];
            for (int i = 0; i < managed.Length; i++) managed[i] = bytes[i];
            return Convert.ToBase64String(managed);
        }

        public static CarSaveData Deserialize(string b64)
        {
            var back = Convert.FromBase64String(b64);
            var il2 = new Il2CppStructArray<byte>(back.Length);
            for (int i = 0; i < back.Length; i++) il2[i] = back[i];
            var obj = Il2CppMemoryPack.MemoryPackSerializer.Deserialize(Il2CppType.Of<CarSaveData>(), new Il2CppSystem.ReadOnlySpan<byte>(il2), null);
            return obj?.TryCast<CarSaveData>();
        }

        /// <summary>Stan auta jako tekst, sprawdzony odczytem (ten sam CarUID i model). null = nie wolno usuwać auta ze sceny.</summary>
        public static string Capture(CarLoader cl, out int mileage, out int year, out int config, out string error)
        {
            mileage = 0; year = 0; config = 0; error = "";
            try
            {
                if (!cl.TryCreateCarSave(out CarSaveData sd) || sd == null) { error = "The game could not read this car."; return null; }
                string b64 = Serialize(sd);
                var check = Deserialize(b64);
                if (check == null || check.CarUID != cl.CarUID || check.CarID != cl.CarID) { error = "Car data check failed."; return null; }
                try { mileage = (int)Math.Min(int.MaxValue, check.CarInfoData.Mileage); year = check.CarInfoData.Year; } catch { }
                config = check.Config;
                return b64;
            }
            catch (Exception ex) { error = "Car data error: " + ex.Message; CarRentalPlugin.Log.Warning($"[CRC:CAR] capture {cl?.CarID} failed: {ex}"); return null; }
        }

        public static bool RemoveFromScene(CarLoader cl)
        {
            try { cl.DeleteCar(Il2Cpp.DeleteCarReason.Generic); return string.IsNullOrWhiteSpace(cl.CarID); }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAR] DeleteCar failed: {ex.Message}"); return false; }
        }

        // ── Wczytanie auta z danych na wolne miejsce: transakcja (wzór OXL GameBridge.DoSpawn) ────────────
        // Wolne miejsce = pusty CarID (po DeleteCar loader ma IsCarLoaded()=true, CarStorage.md 3). Miejsce z gry może nie przyjąć auta:
        // 3 s bez CarID = następne puste miejsce. Wynik: auto z tym samym CarUID w scenie albo komunikat dla gracza.

        // DeleteCar i LoadCarFromFile uruchamiają w grze UnloadUnusedAssets: ochronę PanelSettings monitora robi BlastCoreOS (od 2026-11-30, CarStorage.md 10).
        public static void Spawn(string b64, ulong expectedUid, Action<bool, string> onDone)
        {
            MelonCoroutines.Start(DoSpawn(b64, expectedUid, onDone));
        }

        private static IEnumerator DoSpawn(string b64, ulong expectedUid, Action<bool, string> onDone)
        {
            CarSaveData sd = null;
            try { sd = Deserialize(b64); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAR] spawn data error: {ex.Message}"); }
            if (sd == null) { onDone(false, "Car data is damaged, the car cannot be brought."); yield break; }

            var candidates = new List<CarLoader>();
            try
            {
                var first = Il2CppCMS.Garage.CarLoaderPlaces.Get().GetPlaceForLoadCar();
                if (first != null && string.IsNullOrWhiteSpace(first.CarID)) candidates.Add(first);
                foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>())
                    if (cl != null && string.IsNullOrWhiteSpace(cl.CarID) && !candidates.Exists(c => c.Pointer == cl.Pointer)) candidates.Add(cl);
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAR] free places failed: {ex.Message}"); }

            foreach (var place in candidates)
            {
                bool started = false;
                try { place.StartCoroutine(place.LoadCarFromFile(sd)); started = true; }
                catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:CAR] LoadCarFromFile on {place.gameObject.name} failed: {ex.Message}"); }
                if (!started) continue;
                float wait = 3f;
                while (string.IsNullOrWhiteSpace(place.CarID) && wait > 0f) { wait -= 0.1f; yield return new WaitForSeconds(0.1f); }
                if (string.IsNullOrWhiteSpace(place.CarID)) { CarRentalPlugin.Log.Warning($"[CRC:CAR] {place.gameObject.name} did not take the car, trying the next place."); continue; }
                // Tuż po ustawieniu CarID gra potrafi pokazać tymczasowy CarUID (test 2026-11-30: 18527 zamiast 168272, po kilku sekundach
                // wrócił prawidłowy). Return to fleet szuka auta po CarUID, więc czekamy na właściwy numer, zanim zgłosimy sukces.
                ulong uid = 0;
                float uidWait = 6f;
                while (uidWait > 0f)
                {
                    try { uid = place.CarUID; } catch { }
                    if (uid == expectedUid) break;
                    uidWait -= 0.2f;
                    yield return new WaitForSeconds(0.2f);
                }
                CarRentalPlugin.Log.Msg($"[CRC:CAR] spawned {place.CarID} uid={uid} in {place.gameObject.name} (waited {6f - uidWait:F1}s for uid)");
                if (uid != expectedUid) CarRentalPlugin.Log.Warning($"[CRC:CAR] spawned uid {uid} differs from expected {expectedUid}");
                onDone(true, "");
                yield break;
            }
            onDone(false, "Garage parking is full. Make room and try again.");
        }
    }
}
