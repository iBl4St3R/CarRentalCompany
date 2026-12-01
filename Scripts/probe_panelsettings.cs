// Tylko odczyt: wszystkie PanelSettings w pamięci, tryb renderowania i hideFlags (czy chronione przed UnloadUnusedAssets).
foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UnityEngine.UIElements.PanelSettings>()))
{
    var ps = o.TryCast<UnityEngine.UIElements.PanelSettings>();
    if (ps == null) continue;
    Print($"[probe] PanelSettings '{ps.name}' mode={ps.renderMode} hideFlags={ps.hideFlags}");
}
