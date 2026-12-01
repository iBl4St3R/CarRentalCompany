// Pokazuje komunikat gry (UIManager.ShowPopup) typu GameMode: kandydat na stały komunikat (ukrywany przez HidePopup(..., GameMode)). Ukrycie: try_popup_hide.cs.
Il2CppCMS.UI.UIManager.Get().ShowPopup("CAR RENTAL TEST: company balance is negative. Pay your bills.", Il2Cpp.PopupType.GameMode, true);
Print("[probe] popup GameMode shown");
