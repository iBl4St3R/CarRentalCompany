// CarPhotos.cs
// Obrazek auta na stronie: własne zdjęcie gracza (wklejone ze schowka BlastCoreOS, plik w danych firmy) albo miniatura auta z gry
// (ThumbnailsProvider, jak wiki AutoFreaks). Zdjęcia gracza są per zapis gry: DataRoot/CarRental/photos/<Id>.png.
// Tekstury z dysku dostają DontUnloadUnusedAsset: DeleteCar / LoadCarFromFile wołają w grze UnloadUnusedAssets (CarStorage.md 10).

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CarRentalCompany
{
    public static class CarPhotos
    {
        private static readonly Dictionary<int, Texture2D> _cache = new Dictionary<int, Texture2D>();

        // ── Miniatura z gry ──────────────────────────────────────────────
        /// <summary>Miniatura wersji auta z gry; null, gdy gra ma tylko obrazek "brak zdjęcia".</summary>
        public static Sprite GameThumb(string carId, int config)
        {
            try
            {
                var tp = Il2CppCMS.Core.GameInventory.Instance?.ThumbnailsProvider;
                if (tp == null) return null;
                var s = tp.GetCarThumb(carId, config);
                if (s == null) return null;
                var none = tp.GetNoImageCar();
                if (none != null && s.Pointer == none.Pointer) return null;
                return s;
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:PHOTO] thumb {carId}/{config}: {ex.Message}"); return null; }
        }

        // ── Zdjęcie gracza ───────────────────────────────────────────────
        private static string PathOf(int id) { string dir = CompanyStore.PhotosDir; return dir == null ? null : Path.Combine(dir, id + ".png"); }

        public static bool HasPhoto(int id) { string p = PathOf(id); return p != null && File.Exists(p); }

        public static Texture2D Photo(int id)
        {
            if (_cache.TryGetValue(id, out var t) && t != null) return t;
            string path = PathOf(id);
            if (path == null || !File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(bytes.Length);
                for (int i = 0; i < bytes.Length; i++) il2[i] = bytes[i];
                if (!ImageConversion.LoadImage(tex, il2)) return null;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _cache[id] = tex;
                return tex;
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:PHOTO] load {path}: {ex.Message}"); return null; }
        }

        /// <summary>Zmiana zapisu gry: tekstury innego zapisu do zwolnienia.</summary>
        public static void ClearCache()
        {
            foreach (var t in _cache.Values) { try { if (t != null) UnityEngine.Object.Destroy(t); } catch { } }
            _cache.Clear();
        }

        // API BlastCoreOS (od wersji po 0.2.1): BlastCoreOSAPI.TryGetClipboardImagePng(out byte[], out string, out string). Starsza wersja = brak przycisku.
        private static MethodInfo _clipApi;
        private static bool _clipResolved;

        public static bool PasteAvailable
        {
            get
            {
                if (!_clipResolved)
                {
                    _clipResolved = true;
                    try { _clipApi = typeof(BlastCoreOS.BlastCoreWebAPI).Assembly.GetType("BlastCoreOS.BlastCoreOSAPI")?.GetMethod("TryGetClipboardImagePng", BindingFlags.Public | BindingFlags.Static); }
                    catch { _clipApi = null; }
                    CarRentalPlugin.Log.Msg($"[CRC:PHOTO] BlastCoreOS clipboard photo API {(_clipApi != null ? "found" : "missing (BlastCoreOS too old), Paste photo hidden")}");
                }
                return _clipApi != null;
            }
        }

        /// <summary>Zdjęcie ze schowka BlastCoreOS jako zdjęcie auta. Tylko główny wątek (klik). "" = sukces, inaczej komunikat dla gracza.</summary>
        public static string Paste(int id)
        {
            if (!PasteAvailable) return "Update BlastCoreOS to paste photos.";
            if (CompanyStore.FindById(id) == null) return "Unknown car.";
            string path = PathOf(id);
            if (path == null) return "Company data is not ready yet.";
            var args = new object[3];
            bool ok;
            try { ok = (bool)_clipApi.Invoke(null, args); }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:PHOTO] clipboard API failed: {ex.InnerException?.Message ?? ex.Message}"); return "Could not read the clipboard."; }
            if (!ok || !(args[0] is byte[] png) || png.Length == 0) return args[2] as string ?? "Copy a photo on the desktop first.";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, png);
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:PHOTO] save {path}: {ex.Message}"); return "Could not save the photo."; }
            Forget(id);
            CarRentalPlugin.Log.Msg($"[CRC:PHOTO] #{id} photo '{args[1]}' ({png.Length} bytes)");
            return "";
        }

        public static string Remove(int id)
        {
            string path = PathOf(id);
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:PHOTO] delete {path}: {ex.Message}"); return "Could not remove the photo."; }
            Forget(id);
            return "";
        }

        private static void Forget(int id)
        {
            if (_cache.TryGetValue(id, out var t)) { try { if (t != null) UnityEngine.Object.Destroy(t); } catch { } _cache.Remove(id); }
        }
    }
}
