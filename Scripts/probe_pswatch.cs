// Tylko odczyt, 4 minuty: co 0,25 s stan PanelSettings (ile WorldSpace, tryb dokumentów BlastCoreOS, tryb 2D BlastCoreOS). Do logu tylko zmiany.
var t2d = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "BlastCoreOS")?.GetType("BlastCoreOS.BlastCoreScreenDisplay2D");
var isActive = t2d?.GetProperty("IsActive");
System.Collections.IEnumerator Watch()
{
    string last = "";
    float end = Time.realtimeSinceStartup + 240f;
    while (Time.realtimeSinceStartup < end)
    {
        string s;
        try
        {
            int world = 0, total = 0;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UnityEngine.UIElements.PanelSettings>())) { var p = o.TryCast<UnityEngine.UIElements.PanelSettings>(); if (p == null) continue; total++; if (p.renderMode == UnityEngine.UIElements.PanelRenderMode.WorldSpace) world++; }
            var docs = new System.Collections.Generic.List<string>();
            foreach (var d in UnityEngine.Object.FindObjectsOfType<UnityEngine.UIElements.UIDocument>(true)) if (d.gameObject.name.StartsWith("BlastCoreOS_ScreenUI")) docs.Add($"{d.gameObject.name.Substring(20)}={(d.panelSettings == null ? "null" : d.panelSettings.renderMode.ToString())}");
            bool act = isActive != null && (bool)isActive.GetValue(null);
            s = $"PS total={total} world={world} 2D={act} docs: {string.Join(", ", docs)}";
        }
        catch (Exception ex) { s = "ERR " + ex.Message; }
        if (s != last) { MelonLoader.MelonLogger.Msg("[pswatch] " + s); last = s; }
        yield return new WaitForSeconds(0.25f);
    }
    MelonLoader.MelonLogger.Msg("[pswatch] done");
}
MelonLoader.MelonCoroutines.Start(Watch());
Print("[probe] pswatch started for 240 s");
