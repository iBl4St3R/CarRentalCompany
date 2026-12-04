using System;
using MelonLoader;

[assembly: MelonInfo(typeof(CarRentalCompany.CarRentalPlugin), "CarRentalCompany", "1.1.1", "iBlaster")]
[assembly: MelonGame("Red Dot Games", "Car Mechanic Simulator 2027 Demo")]
[assembly: MelonGame("Red Dot Games", "Car Mechanic Simulator 2027")]

namespace CarRentalCompany
{
    // 0.6.1 (2026-11-30): strona carrental.com w BlastCoreOS, firma, flota, konto firmy, kierowcy, rozliczenie o 06:00 (4a), klienci, dowozy, zużycie, opinie, trendy, fame i reklamy, kalendarz, mail (4b), ubezpieczenia, zdarzenia, raport stanu, mycie (4c), dziennik kierowców, opieka nad autami, Renting, popyt w ustawieniach, raport z wiedzy mechanika (0.6.1). Wizja: Docs/Design/vision.md.
    public class CarRentalPlugin : MelonMod
    {
        internal static MelonLogger.Instance Log => Melon<CarRentalPlugin>.Logger;

        private bool _registered, _inGarage;
        private float _tick;

        public override void OnInitializeMelon()
        {
            Log.Msg("[CRC] Loaded 1.1.1");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (sceneName == null || !sceneName.ToLower().Contains("garage")) return;
            Log.Msg($"[CRC] Garage scene loaded: {sceneName}");
            // Nazwa w historii banku Redline (kolumna "From").
            try { BlastCoreOS.BlastCoreBankAPI.RegisterMod(FleetService.BankModId, "Car Rental"); }
            catch (Exception ex) { Log.Warning($"[CRC:BANK] RegisterMod failed: {ex.Message}"); }
            if (!_registered)
            {
                try { RentalSite.Register(); _registered = true; }
                catch (Exception ex) { Log.Warning($"[CRC:SITE] page registration failed (BlastCoreOS missing?): {ex.Message}"); }
            }
            Notices.RegisterCalendar();
            // Dane firmy są per zapis gry: czekamy, aż BlastCoreOS poda slot (OnUpdate).
            CompanyStore.Reset();
            GameClock.Reset();
            Economy.ResetDebtBar();
            _inGarage = true;
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (sceneName != null && sceneName.ToLower().Contains("garage")) { try { Simulation.Flush(); } catch { } _inGarage = false; CompanyStore.Reset(); }
        }

        public override void OnUpdate()
        {
            if (!_inGarage) return;
            if (!CompanyStore.Ready) { CompanyStore.TryActivate(); return; }
            // Raz na sekundę: rozliczenie o 06:00 (economy.md 4) i stały pasek przy ujemnym saldzie.
            _tick += UnityEngine.Time.unscaledDeltaTime;
            if (_tick < 1f) return;
            _tick = 0f;
            try { Simulation.Tick(); Economy.TickBilling(); Economy.UpdateDebtBar(); }
            catch (Exception ex) { Log.Warning($"[CRC:ECO] tick failed: {ex.Message}"); }
        }
    }
}
