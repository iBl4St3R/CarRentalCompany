// Stały przewijany pasek gry (PopupManager25.ShowScrollingPopup). Najpierw lista aktywnych numerów (tylko odczyt), potem nasz pasek na numerze 200.
var pm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.UI.Popup.PopupManager25>();
if (pm == null) { Print("[probe] PopupManager25 not found"); return; }
var active = new System.Collections.Generic.List<int>();
for (int i = 0; i < 256; i++) { try { if (pm.IsScrollingPopupActive((byte)i)) active.Add(i); } catch { } }
Print($"[probe] active scrolling popups before: {string.Join(", ", active)}");
pm.ShowScrollingPopup((byte)200, "CAR RENTAL TEST: company balance is negative. Pay your bills.", false);
Print($"[probe] shown id 200, active now={pm.IsScrollingPopupActive((byte)200)}");
