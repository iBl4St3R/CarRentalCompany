// Tylko odczyt: PartScript.IsExamined na obiektach części w scenie (czy gra trzyma flagę obejrzenia na części, a nie tylko w zapisie).
var all = UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.PartScript>();
int n = 0, ex = 0; var names = new System.Collections.Generic.List<string>();
foreach (var ps in all) { n++; try { if (ps.IsExamined) { ex++; if (names.Count < 15) names.Add(ps.name); } } catch { } }
Print($"[probe] PartScript total={n} examined={ex}: {string.Join(", ", names)}");
