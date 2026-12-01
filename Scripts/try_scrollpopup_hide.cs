// Ukrywa pasek z try_scrollpopup.cs (numer 200).
var pm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.UI.Popup.PopupManager25>();
pm.HideScrollingPopup((byte)200, false);
Print($"[probe] hidden id 200, active now={pm.IsScrollingPopupActive((byte)200)}");
