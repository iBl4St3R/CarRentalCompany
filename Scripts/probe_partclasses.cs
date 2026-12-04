// Tylko odczyt: nazwy części WN82ML z grupą (ścieżka) i danymi sklepu z BlastCoreGameDataAPI (dział, cena). Podstawa klas części w wear.md (2026-12-02).
CarLoader cl = null;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>()) { if (string.IsNullOrEmpty(c.CarID)) continue; string n = ""; try { n = c.FrontLicensePlate?.Number ?? ""; } catch { } if (n.Replace(" ", "").ToUpperInvariant() == "WN82ML") cl = c; }
if (cl == null || !cl.TryCreateCarSave(out CarSaveData sd)) { Print("[probe] not found"); return; }
var seen = new System.Collections.Generic.HashSet<string>(); var rows = new System.Collections.Generic.List<string>(); int miss = 0;
foreach (var p in sd.Parts)
{
    string path = p.Path ?? ""; int k = path.IndexOf('/'); string g = k > 0 ? path.Substring(0, k) : path;
    string id = path.Split('/').Last(); int q = id.IndexOf('('); if (q > 0) id = id.Substring(0, q);
    if (!seen.Add(g + "|" + id)) continue;
    string shop = "-"; if (BlastCoreOS.BlastCoreGameDataAPI.TryGetPart(id, out var gp) && gp != null) shop = $"{gp.ShopGroup}/{gp.Price}"; else miss++;
    rows.Add($"{g}:{id}={shop}");
}
Print($"[probe] unique={rows.Count} noShopData={miss}");
for (int i = 0; i < rows.Count; i += 12) Print("[probe] " + string.Join(" | ", rows.Skip(i).Take(12)));
