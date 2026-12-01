// Tylko odczyt (OpenQuestions 1, 2): wszystkie auta w scenie, identyfikatory, tablice, CarSaveData z gry (TryCreateCarSave).
var all = UnityEngine.Object.FindObjectsOfType<CarLoader>();
Print($"[probe] CarLoaders in scene: {all.Length}");
foreach (var cl in all)
{
    try
    {
        string id = cl.CarID;
        if (string.IsNullOrWhiteSpace(id)) continue;
        string front = "?", rear = "?", factory = "?";
        try { var f = cl.FrontLicensePlate; front = f == null ? "<no part>" : $"'{f.Number}' has={f.HasNumber()} factory={f.IsFactoryNumber()}"; } catch (Exception ex) { front = "ERR " + ex.Message; }
        try { var r = cl.RearLicensePlate; rear = r == null ? "<no part>" : $"'{r.Number}' has={r.HasNumber()} factory={r.IsFactoryNumber()}"; } catch (Exception ex) { rear = "ERR " + ex.Message; }
        try { factory = cl.FactoryLicensePlateNumber.ToString(); } catch (Exception ex) { factory = "ERR " + ex.Message; }
        string uid = "?";
        try { uid = cl.CarUID.ToString(); } catch (Exception ex) { uid = "ERR " + ex.Message; }
        var p = cl.transform.position;
        Print($"[probe] {cl.gameObject.name} car={id} uid={uid} pos=({p.x:F1},{p.y:F1},{p.z:F1})");
        Print($"[probe]   plates front={front} rear={rear} factoryNum='{factory}'");
        CarSaveData sd = null;
        bool ok = false;
        try { ok = cl.TryCreateCarSave(out sd); } catch (Exception ex) { Print("[probe]   TryCreateCarSave ERR " + ex.Message); }
        if (ok && sd != null)
        {
            string info = "?";
            try { var ci = sd.CarInfoData; info = ci == null ? "null" : $"mileage={ci.Mileage} year={ci.Year} buy={ci.BuyPrice}"; } catch (Exception ex) { info = "ERR " + ex.Message; }
            int parts = -1, carParts = -1, wheels = -1;
            try { parts = sd.Parts == null ? 0 : sd.Parts.Length; } catch { }
            try { carParts = sd.CarParts == null ? 0 : sd.CarParts.Length; } catch { }
            try { wheels = sd.Wheels == null ? 0 : sd.Wheels.Length; } catch { }
            Print($"[probe]   save: CarID={sd.CarID} cfg={sd.Config} UID='{sd.UID}' CarUID={sd.CarUID} customer={sd.CustomerCar} working={sd.CarWorkingState} {info}");
            Print($"[probe]   save: parts={parts} carParts={carParts} wheels={wheels} engineSwap='{sd.EngineSwap}' factoryPlate='{sd.FactoryLicensePlateNumber}' color={sd.FactoryColor} returnPlace={sd.ReturnPlaceIndex}");
        }
        else Print($"[probe]   TryCreateCarSave returned {ok}");
    }
    catch (Exception ex) { Print("[probe] loader ERR " + ex.Message); }
}
