// Tylko odczyt (OpenQuestions 3): co gra mówi o uruchomieniu silnika. CheckEngineState bez aktualizacji stanu (updateWorkingState=false).
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>())
{
    if (string.IsNullOrEmpty(cl.CarID)) continue;
    string es = "?", ws = "?", ws2 = "?";
    float avg = -1f;
    try { es = Il2Cpp.CarHelper.CheckEngineState(cl, false, out avg).ToString(); } catch (Exception ex) { es = "ERR " + ex.Message; }
    try { ws = cl.CarWorkingState.ToString(); } catch (Exception ex) { ws = "ERR " + ex.Message; }
    try { ws2 = Il2CppCMS.Core.Car.CarLoaderExtension.GetCarWorkingState(cl).ToString(); } catch (Exception ex) { ws2 = "ERR " + ex.Message; }
    Print($"[probe] {cl.CarID} uid={cl.CarUID} plate={cl.FrontLicensePlate?.Number} engineState={es} enginePartsAvg={avg:F3} CarWorkingState={ws} GetCarWorkingState={ws2}");
}
