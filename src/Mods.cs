// Detects which mods are installed in the game and what they change for the editor.
// Without the game (or without mods) everything behaves like vanilla.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace IrrEditor
{
    public class ModInfo
    {
        public string Name;
        public string Kind;      // "pak", "UE4SS"
        public string Path;
        public int Items;        // ID_ item assets found in the pak
        public string Effect;    // human readable, localized
    }

    public static class Mods
    {
        /// <summary>Game root ("...\PROJECT QUARANTINE"), null when not found.</summary>
        public static string GameDir;
        public static List<ModInfo> List = new List<ModInfo>();
        /// <summary>Asset names ("ID_Something") that installed mods ship.</summary>
        public static HashSet<string> ModAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Stack limits changed at runtime by script mods: item definition → (limit stored in the save → real limit).</summary>
        public static Dictionary<string, Dictionary<int, int>> StackMaps = new Dictionary<string, Dictionary<int, int>>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, int> StackFixed = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static bool Detected { get { return GameDir != null; } }
        public static bool Any { get { return List.Count > 0; } }

        static readonly string[] BuiltInUe4ss = { "BPML_GenericFunctions", "BPModLoaderMod", "CheatManagerEnablerMod", "ConsoleCommandsMod",
            "ConsoleEnablerMod", "Keybinds", "LineTraceMod", "SplitScreenMod", "shared", "ActorDumperMod", "jsbLuaProfilerMod" };

        public static void Load()
        {
            List.Clear(); ModAssets.Clear(); StackMaps.Clear(); StackFixed.Clear(); Learned.Clear();
            GameDir = FindGame();
            if (GameDir == null) return;
            try { ScanPaks(Path.Combine(GameDir, @"Test_C\Content\Paks")); } catch { }
            try { ScanUe4ss(Path.Combine(GameDir, @"Test_C\Binaries\Win64")); } catch { }
        }

        // ---------- game folder ----------

        public static string FindGame()
        {
            var cand = new List<string>();
            var saved = Settings.Get("game");
            if (!string.IsNullOrEmpty(saved)) cand.Add(saved);
            try
            {
                string steam = null;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) if (k != null) steam = k.GetValue("SteamPath") as string;
                if (steam == null)
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")) if (k != null) steam = k.GetValue("InstallPath") as string;
                if (steam != null)
                {
                    steam = steam.Replace('/', '\\');
                    cand.Add(Path.Combine(steam, @"steamapps\common\PROJECT QUARANTINE"));
                    var vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdf))
                        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\""))
                            cand.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\PROJECT QUARANTINE"));
                }
            }
            catch { }
            foreach (var c in cand) if (IsGameDir(c)) return c;
            return null;
        }

        public static bool IsGameDir(string d)
        {
            try { return d != null && Directory.Exists(Path.Combine(d, @"Test_C\Content\Paks")); } catch { return false; }
        }

        // ---------- .pak / IoStore mods ----------

        static readonly Regex VanillaPak = new Regex(@"^pakchunk\d+(optional)?-Windows$|^global$", RegexOptions.IgnoreCase);
        static readonly Regex AssetName = new Regex(@"(ID_[A-Za-z0-9_\-]+)\.uasset");

        static void ScanPaks(string dir)
        {
            if (!Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "*.pak", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(dir, "*.utoc", SearchOption.AllDirectories));
            var byName = new Dictionary<string, ModInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files.OrderBy(x => x))
            {
                var bare = Path.GetFileNameWithoutExtension(f);
                if (VanillaPak.IsMatch(bare)) continue;
                var names = f.EndsWith(".utoc", StringComparison.OrdinalIgnoreCase) ? ReadSmall(f) : PakIndexText(f);
                var ids = names == null ? new List<string>() : AssetName.Matches(names).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                foreach (var id in ids) ModAssets.Add(id);
                var nice = Nice(bare);
                ModInfo mi;
                if (!byName.TryGetValue(nice, out mi)) { mi = new ModInfo { Name = nice, Kind = "pak", Path = f }; byName[nice] = mi; List.Add(mi); }
                mi.Items += ids.Count;
            }
        }

        public static string Nice(string bare)
        {
            var n = Regex.Replace(bare, @"^pakchunk\d+-", "", RegexOptions.IgnoreCase);
            n = Regex.Replace(n, @"_P$", "", RegexOptions.IgnoreCase);
            if (n.Equals("irrmm", StringComparison.OrdinalIgnoreCase)) n = "irrmm (IRR mod merger)";
            return n;
        }

        static string ReadSmall(string f)
        {
            var fi = new FileInfo(f);
            if (fi.Length > 64L << 20) return null;
            return Encoding.GetEncoding(28591).GetString(File.ReadAllBytes(f));
        }

        /// <summary>The pak index (file names) as Latin-1 text. Uses the footer when the index is not encrypted,
        /// otherwise falls back to the end of the file, where the index usually lives.</summary>
        static string PakIndexText(string f)
        {
            using (var fs = File.OpenRead(f))
            {
                long len = fs.Length;
                int tailN = (int)Math.Min(len, 1024);
                var tail = new byte[tailN];
                fs.Seek(len - tailN, SeekOrigin.Begin); ReadFull(fs, tail);
                for (int i = tailN - 4; i >= 1; i--)
                {
                    if (tail[i] != 0xE1 || tail[i + 1] != 0x12 || tail[i + 2] != 0x6F || tail[i + 3] != 0x5A) continue;
                    if (i + 4 + 4 + 16 > tailN) continue;
                    bool encrypted = tail[i - 1] != 0;
                    long off = BitConverter.ToInt64(tail, i + 8), size = BitConverter.ToInt64(tail, i + 16);
                    if (encrypted || off <= 0 || size <= 0 || off + size > len) break;
                    // v10+ keeps the directory index (the file names) after the primary index: read to the end
                    size = len - off;
                    if (size > 128L << 20) break;
                    var idx = new byte[size];
                    fs.Seek(off, SeekOrigin.Begin); ReadFull(fs, idx);
                    return Encoding.GetEncoding(28591).GetString(idx);
                }
                int n = (int)Math.Min(len, 24L << 20);
                var b = new byte[n];
                fs.Seek(len - n, SeekOrigin.Begin); ReadFull(fs, b);
                return Encoding.GetEncoding(28591).GetString(b);
            }
        }

        static void ReadFull(Stream s, byte[] b)
        {
            int got = 0;
            while (got < b.Length) { int r = s.Read(b, got, b.Length - got); if (r <= 0) break; got += r; }
        }

        // ---------- UE4SS (Lua) mods ----------

        static void ScanUe4ss(string win64)
        {
            string modsDir = null;
            foreach (var c in new[] { Path.Combine(win64, @"ue4ss\Mods"), Path.Combine(win64, "Mods") })
                if (Directory.Exists(c)) { modsDir = c; break; }
            if (modsDir == null) return;
            var listed = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var txt = Path.Combine(modsDir, "mods.txt");
            if (File.Exists(txt))
                foreach (var line in File.ReadAllLines(txt))
                {
                    var m = Regex.Match(line, @"^\s*([^;:]+?)\s*:\s*([01])");
                    if (m.Success) listed[m.Groups[1].Value] = m.Groups[2].Value == "1";
                }
            foreach (var d in Directory.GetDirectories(modsDir).OrderBy(x => x))
            {
                var name = Path.GetFileName(d);
                if (BuiltInUe4ss.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
                bool on;
                bool enabled = File.Exists(Path.Combine(d, "enabled.txt")) || (listed.TryGetValue(name, out on) && on);
                if (!enabled) continue;
                var mi = new ModInfo { Name = name, Kind = "UE4SS", Path = d };
                List.Add(mi);
                var scripts = Path.Combine(d, "Scripts");
                if (Directory.Exists(scripts))
                    foreach (var lua in Directory.GetFiles(scripts, "*.lua", SearchOption.AllDirectories))
                        try { ReadStackRules(mi, File.ReadAllText(lua)); } catch { }
            }
        }

        /// <summary>Script mods that raise MaxStack at runtime (the save keeps the original limit), e.g.
        /// TARGET_STACKS = { [30] = 60, [60] = 120 } applied to a list of "/Game/...ID_x.ID_x" items.</summary>
        static void ReadStackRules(ModInfo mi, string lua)
        {
            if (lua.IndexOf("MaxStack", StringComparison.Ordinal) < 0) return;
            var paths = Regex.Matches(lua, "\"(/Game/[^\"]+?\\.ID_[^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            if (paths.Count == 0) return;
            var map = new Dictionary<int, int>();
            foreach (Match m in Regex.Matches(lua, @"\[\s*(\d+)\s*\]\s*=\s*(\d+)"))
                map[int.Parse(m.Groups[1].Value)] = int.Parse(m.Groups[2].Value);
            int fixedVal = 0;
            if (map.Count == 0)
            {
                var f = Regex.Match(lua, @"MaxStack\s*=\s*(\d+)");
                if (!f.Success) return;
                fixedVal = int.Parse(f.Groups[1].Value);
            }
            foreach (var p in paths)
            {
                if (map.Count > 0) StackMaps[p] = map; else StackFixed[p] = fixedVal;
            }
            mi.Effect = map.Count > 0
                ? L.T("stacky " + paths.Count + " předmětů: ", "stacks of " + paths.Count + " items: ") + string.Join(", ", map.Select(kv => kv.Key + "→" + kv.Value))
                : L.T("stacky " + paths.Count + " předmětů na " + fixedVal, "stacks of " + paths.Count + " items set to " + fixedVal);
        }

        // ---------- what the editor asks ----------

        /// <summary>Limits taken from fresh vendor stock, used when the game already saves the raised limit.</summary>
        public static Dictionary<string, int> Learned = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public static bool SavesRaised;

        /// <summary>Since game 1.4.1 the save stores the limit a script mod raised (older versions kept the original).
        /// Rules like 30→60, 60→120 are then ambiguous for a saved 60, so when the vendor's fresh stock shows raised
        /// limits, take each item's limit from the vendor instead of applying the rule again.</summary>
        public static void LearnFromVendor(InvSave vendor)
        {
            Learned.Clear(); SavesRaised = false;
            if (vendor == null || StackMaps.Count == 0) return;
            var vmax = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in vendor.ItemsByUid.Values)
            {
                if (!StackMaps.ContainsKey(it.Def)) continue;
                int m; vmax.TryGetValue(it.Def, out m);
                vmax[it.Def] = Math.Max(m, it.MaxStack);
            }
            // raised values are being saved if some item shows a rule's result that isn't itself a rule's input
            bool savesRaised = vmax.Any(kv => StackMaps[kv.Key].ContainsValue(kv.Value) && !StackMaps[kv.Key].ContainsKey(kv.Value));
            SavesRaised = savesRaised;
            if (!savesRaised) return;
            foreach (var kv in vmax) Learned[kv.Key] = kv.Value;
        }

        /// <summary>The stack limit the game really uses for this item.</summary>
        public static int StackLimit(string def, int saved)
        {
            Dictionary<int, int> map; int v;
            if (Learned.TryGetValue(def, out v)) return Math.Max(v, saved);
            // the game saves raised limits but the vendor has none of this item: trust the save (never overfill)
            if (SavesRaised) return saved;
            if (StackMaps.TryGetValue(def, out map) && map.TryGetValue(saved, out v)) return Math.Max(v, saved);
            if (StackFixed.TryGetValue(def, out v)) return Math.Max(v, saved);
            return saved;
        }

        /// <summary>False only when we can see the game's mods and none of them ships this mod item
        /// (its mod was uninstalled – the game would drop or choke on it).</summary>
        public static bool IsAvailable(string def)
        {
            if (!Detected) return true;
            if (def.IndexOf("/Items/", StringComparison.OrdinalIgnoreCase) >= 0 && def.IndexOf("/Mods/", StringComparison.OrdinalIgnoreCase) < 0) return true;
            var id = def.Substring(def.LastIndexOf('.') + 1);
            return ModAssets.Contains(id);
        }
    }

    /// <summary>key=value lines in %APPDATA%\IRR-InventoryEditor\settings.ini.</summary>
    public static class Settings
    {
        public static string PathIni
        {
            get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "IRR-InventoryEditor", "settings.ini"); }
        }

        static Dictionary<string, string> Read()
        {
            var d = new Dictionary<string, string>();
            try
            {
                if (File.Exists(PathIni))
                    foreach (var line in File.ReadAllLines(PathIni))
                    {
                        int i = line.IndexOf('=');
                        if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                    }
            }
            catch { }
            return d;
        }

        public static string Get(string key) { string v; return Read().TryGetValue(key, out v) ? v : null; }

        public static void Set(string key, string value)
        {
            try
            {
                var d = Read();
                if (value == null) d.Remove(key); else d[key] = value;
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathIni));
                File.WriteAllLines(PathIni, d.Select(kv => kv.Key + "=" + kv.Value).ToArray());
            }
            catch { }
        }
    }
}
