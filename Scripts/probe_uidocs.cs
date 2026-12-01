// Tylko odczyt: wszystkie UIDocument w scenie, ich PanelSettings (tryb, nazwa, hideFlags) i czy obiekt jest aktywny.
foreach (var d in UnityEngine.Object.FindObjectsOfType<UnityEngine.UIElements.UIDocument>(true))
{
    string ps = "null";
    try { var p = d.panelSettings; if (p != null) ps = $"'{p.name}' mode={p.renderMode} flags={p.hideFlags} sort={p.sortingOrder}"; } catch (Exception ex) { ps = "ERR " + ex.Message; }
    string root = "?";
    try { var r = d.rootVisualElement; root = r == null ? "null" : $"children={r.childCount} bg={r.resolvedStyle.backgroundColor}"; } catch (Exception ex) { root = "ERR " + ex.Message; }
    Print($"[probe] UIDocument go='{d.gameObject.name}' active={d.gameObject.activeInHierarchy} enabled={d.enabled} ps={ps} root={root}");
}
