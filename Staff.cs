// Staff.cs
// Kierowcy firmy (vision.md 4, economy.md 2): zatrudnij / zwolnij bez kosztów, losowe imię i avatar z paczki moda
// (Mods/CarRentalCompany/Resources/avatars/{male,female}/*.png). Te same avatary dostaną klienci w etapie 4b.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CarRentalCompany
{
    public static class Staff
    {
        private static readonly string[] MaleNames = { "Jack", "Tom", "Mike", "Dan", "Paul", "Steve", "Chris", "Mark", "Tony", "Eric", "Frank", "Gary", "Leon", "Oscar", "Ray", "Sam", "Victor", "Wes", "Adam", "Ben" };
        private static readonly string[] FemaleNames = { "Anna", "Kate", "Lisa", "Emma", "Julia", "Sara", "Nina", "Olivia", "Grace", "Holly", "Ivy", "Jane", "Laura", "Mia", "Rose", "Tina", "Vera", "Zoe", "Claire", "Diana" };
        private static readonly string[] Surnames = { "Waters", "Miller", "Brooks", "Carter", "Hayes", "Turner", "Ward", "Price", "Bennett", "Reed", "Foster", "Gray", "Hughes", "Kelly", "Lane", "Morgan", "Parker", "Quinn", "Stone", "Walsh", "Young", "Ellis", "Fisher", "Grant" };

        private static readonly System.Random Rnd = new System.Random();
        private static readonly Dictionary<string, Texture2D> _avatars = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static string AvatarRoot => Path.Combine(Application.dataPath, "..", "Mods", "CarRentalCompany", "Resources", "avatars");

        /// <summary>Losowa osoba: (imię i nazwisko, avatar względem AvatarRoot). Avatar różny od podanych, gdy się da.</summary>
        public static (string name, string avatar) RandomPerson(ICollection<string> avoidAvatars = null)
        {
            bool female = Rnd.NextDouble() < 0.4;
            string first = female ? FemaleNames[Rnd.Next(FemaleNames.Length)] : MaleNames[Rnd.Next(MaleNames.Length)];
            string name = first + " " + Surnames[Rnd.Next(Surnames.Length)];
            string avatar = "";
            try
            {
                string sub = female ? "female" : "male";
                var files = Directory.Exists(Path.Combine(AvatarRoot, sub)) ? Directory.GetFiles(Path.Combine(AvatarRoot, sub), "*.png") : new string[0];
                var rel = files.Select(f => sub + "/" + Path.GetFileName(f)).ToList();
                var fresh = avoidAvatars == null ? rel : rel.Where(r => !avoidAvatars.Contains(r)).ToList();
                var pool = fresh.Count > 0 ? fresh : rel;
                if (pool.Count > 0) avatar = pool[Rnd.Next(pool.Count)];
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:STAFF] avatars: {ex.Message}"); }
            return (name, avatar);
        }

        public static Texture2D Avatar(string rel)
        {
            if (string.IsNullOrEmpty(rel)) return null;
            if (_avatars.TryGetValue(rel, out var t) && t != null) return t;
            string path = Path.Combine(AvatarRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(bytes.Length);
                for (int i = 0; i < bytes.Length; i++) il2[i] = bytes[i];
                if (!ImageConversion.LoadImage(tex, il2)) return null;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;   // przetrwa UnloadUnusedAssets po DeleteCar / LoadCarFromFile
                _avatars[rel] = tex;
                return tex;
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:STAFF] avatar {rel}: {ex.Message}"); return null; }
        }

        public static string Hire()
        {
            var d = CompanyStore.Data;
            if (!CompanyStore.Ready || !d.Founded) return "Company not founded.";
            var (name, avatar) = RandomPerson(d.Employees.Select(e => e.Avatar).ToList());
            var emp = new Employee { Id = d.NextEmployeeId++, Name = name, Avatar = avatar, HiredHour = GameClock.TotalHours };
            d.Employees.Add(emp);
            if (!CompanyStore.Save()) { d.Employees.Remove(emp); return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:STAFF] hired #{emp.Id} {emp.Name} ({emp.Avatar})");
            return "";
        }

        public static string Fire(int id)
        {
            var d = CompanyStore.Data;
            var emp = d.Employees.Find(e => e.Id == id);
            if (emp == null) return "Unknown employee.";
            d.Employees.Remove(emp);
            if (!CompanyStore.Save()) { d.Employees.Add(emp); return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:STAFF] dismissed #{emp.Id} {emp.Name}");
            return "";
        }
    }
}
