// Tylko odczyt: gdzie stoi każde auto (CarPlace), czy jest na podnośniku i w jakim stanie podnośnik; zajęte miejsca w garażu.
var places = Il2CppCMS.Garage.CarLoaderPlaces.Get();
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>())
{
    if (string.IsNullOrEmpty(cl.CarID)) continue;
    string place = "?", onLifter = "?", lifterState = "?", lifter = "?", onPark = "?";
    try { place = cl.placeNo.ToString(); } catch (Exception ex) { place = "ERR " + ex.Message; }
    try { onLifter = cl.IsCarOnLifter().ToString(); } catch (Exception ex) { onLifter = "ERR " + ex.Message; }
    try { lifterState = cl.GetLifterState().ToString(); } catch (Exception ex) { lifterState = "ERR " + ex.Message; }
    try { lifter = cl.GetConnectedLifter() == null ? "none" : cl.GetConnectedLifter().gameObject.name; } catch (Exception ex) { lifter = "ERR " + ex.Message; }
    try { onPark = places.CarIsOnGarageParkingPlace(cl, false).ToString(); } catch (Exception ex) { onPark = "ERR " + ex.Message; }
    Print($"[probe] {cl.gameObject.name} {cl.CarID} uid={cl.CarUID} place={place} onLifter={onLifter} lifterState={lifterState} lifter={lifter} onGarageParking={onPark}");
}
foreach (Il2Cpp.CarPlace p in new[] { Il2Cpp.CarPlace.CarLifter1, Il2Cpp.CarPlace.CarLifter2, Il2Cpp.CarPlace.CarLifter3 })
{
    try { var occ = places.GetCarLoaderForPlace(p); Print($"[probe] {p}: exists={places.LifterExists(p)} carOnLifter={places.IsCarOnLifter(p)} moving={places.IsLifterMoving(p)} loader={(occ == null ? "none" : occ.gameObject.name + " " + occ.CarID)}"); }
    catch (Exception ex) { Print($"[probe] {p}: ERR {ex.Message}"); }
}
