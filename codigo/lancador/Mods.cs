// Vagenis580: the mods the core loads, and the ones switched off.
// Copyright (C) 2026 Vagenis580 / larp RX 580 port. GPL-3.0-or-later (see licencas\).
//
// The core (apps/larp/src/mods.rs) loads each .dll and .asi right in mods\, bin\mods\ and
// %LOCALAPPDATA%\larp\mods, and nothing of their subfolders: a mod is switched off by moving it to the
// folder's desligados\. Script loaders (VISE, ViceHook's own) are a xinput1_4.dll beside the core,
// which Windows itself loads: LARP_NO_MODS does not stop them, so they are moved aside for a match
// without mods (desligados\<file>.pausado) and back for the next one with them.
//
// ViceHook's own loader stays aside while the core loads ViceHook.dll itself: it gets there first, looks
// for ViceHook's d3d12.dll in mods\ and then in System32, and the whole game ends up on Windows' D3D12
// instead of the vkd3d-proton in bin\ ("no D3D12 device" on Polaris; seen with Kerosene, 24/12/2026).

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace LarpRx580
{
    sealed class ModStore
    {
        const string Off = "desligados", Paused = ".pausado";
        /// Loaders that go beside the core. The package ships none of these.
        static readonly string[] Loaders = { "xinput1_4.dll", "version.dll", "winmm.dll" };
        const long MostBytes = 1L << 30;

        public sealed class Row { public string Name, Kind, File, Path; public bool On, Loader, Incomplete, Spare; }
        public sealed class Known { public string Name, Kind, Url, Match; }

        /// Mods for this build of the game (1.0.2.1), with the page each is downloaded from.
        public static readonly Known[] Catalog =
        {
            new Known { Name = "Kerosene", Kind = "Menu", Url = "https://github.com/ACDevkit/Kerosene/releases", Match = "kerosene" },
            new Known { Name = "Menyoo DX12", Kind = "Menu", Url = "https://github.com/joeplenty/menyoo-dx12/releases", Match = "menyoo" },
            new Known { Name = "VISE", Kind = "Carregador", Url = "https://github.com/letilav0/VISE/releases", Match = "vise" },
        };

        readonly string root, bin;
        public readonly string Folder;
        public ModStore(string root) { this.root = root; bin = Path.Combine(root, "bin"); Folder = Path.Combine(root, "mods"); }

        IEnumerable<string> Folders()
        {
            yield return Folder;
            yield return Path.Combine(bin, "mods");
            var local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (!string.IsNullOrEmpty(local)) yield return Path.Combine(local, "larp", "mods");
        }

        static bool IsMod(string file) => Regex.IsMatch(file, @"\.(dll|asi)$", RegexOptions.IgnoreCase);

        public List<Row> List()
        {
            var rows = new List<Row>();
            foreach (var dir in Folders())
                foreach (var on in new[] { true, false })
                {
                    var from = on ? dir : Path.Combine(dir, Off);
                    if (!Directory.Exists(from)) continue;
                    foreach (var file in Directory.GetFiles(from).Where(IsMod))
                    {
                        var name = Path.GetFileName(file);
                        bool host = name.Equals("ViceHook.dll", StringComparison.OrdinalIgnoreCase);
                        rows.Add(new Row { Name = Path.GetFileNameWithoutExtension(name), Kind = host ? "Carregador" : name.EndsWith(".asi", StringComparison.OrdinalIgnoreCase) ? "Plugin" : "Biblioteca",
                            File = Short(Path.Combine(dir, name)), Path = file, On = on,
                            // Kerosene is a script of ViceHook's: alone it does nothing.
                            Incomplete = name.Equals("Kerosene.asi", StringComparison.OrdinalIgnoreCase) && !File.Exists(Path.Combine(from, "ViceHook.dll")) });
                    }
                }
            foreach (var name in Loaders)
            {
                string on = Path.Combine(bin, name), off = Path.Combine(bin, Off, name);
                var path = File.Exists(on) ? on : File.Exists(off + Paused) ? off + Paused : File.Exists(off) ? off : null;
                if (path == null) continue;
                bool vise = File.Exists(Path.Combine(bin, "vise_core.dll")) && name == "xinput1_4.dll";
                rows.Add(new Row { Name = vise ? "VISE" : Path.GetFileNameWithoutExtension(name), Kind = "Carregador", File = Short(on), Path = path, On = path != off, Loader = true, Spare = path != off && IsSpare(path) });
            }
            return rows.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        string Short(string path) => path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase) ? path.Substring(root.Length + 1) : path;

        public void Set(Row row, bool on)
        {
            if (row.On == on) return;
            var name = Path.GetFileName(row.Path);
            if (name.EndsWith(Paused)) name = name.Substring(0, name.Length - Paused.Length);
            var here = Path.GetDirectoryName(row.Path);
            var dir = Path.GetFileName(here).Equals(Off, StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(here) : here;
            Move(row.Path, on ? Path.Combine(dir, name) : Path.Combine(dir, Off, name));
        }

        /// ViceHook's loader with a ViceHook.dll the core loads by itself.
        bool IsSpare(string path)
        {
            if (!Path.GetFileName(path).StartsWith("xinput1_4.dll", StringComparison.OrdinalIgnoreCase)) return false;
            if (System.Diagnostics.FileVersionInfo.GetVersionInfo(path).InternalName != "ViceHookLoader") return false;
            return Folders().Any(dir => File.Exists(Path.Combine(dir, "ViceHook.dll")));
        }

        /// The keys Kerosene takes under larp. It knows larp by the program's name, which here is another one,
        /// and then puts its menu on F7, larp's own first-person view.
        static readonly (string Name, string Key)[] KeroseneKeys =
            { ("menu_key", "F4"), ("clean_key", "F3"), ("ghost_key", "F1"), ("noclip_key", "F11"), ("first_person_key", "F12") };

        /// Only keys left on "auto": one picked in its menu stays. Its file is made by it in the first match,
        /// so before that one it gets a file with these lines alone.
        void SetKeroseneKeys()
        {
            foreach (var dir in Folders().Where(d => File.Exists(Path.Combine(d, "Kerosene.asi"))))
            {
                var file = Path.Combine(dir, "Kerosene", "settings.ini");
                if (!Directory.Exists(Path.GetDirectoryName(file))) continue;
                var was = File.Exists(file) ? File.ReadAllText(file) : string.Concat(KeroseneKeys.Select(k => k.Name + "=auto\r\n"));
                var now = was;
                foreach (var (name, key) in KeroseneKeys)
                    if (!Regex.IsMatch(now, "(?mi)^[a-z_]+_key=" + key + "\\s*$")) now = Regex.Replace(now, "(?m)^" + name + "=auto(?=\\r?$)", name + "=" + key);
                if (now != was) File.WriteAllText(file, now, new System.Text.UTF8Encoding(false));
            }
        }

        /// Before a match: the loaders beside the core go with "Carregar mods ao iniciar".
        public void Prepare(bool mods)
        {
            if (mods) SetKeroseneKeys();
            foreach (var name in Loaders)
            {
                string on = Path.Combine(bin, name), paused = Path.Combine(bin, Off, name + Paused);
                if (File.Exists(on))
                {
                    if (mods && !IsSpare(on)) continue;
                    if (File.Exists(paused)) Retire(paused);
                    Move(on, paused);
                }
                else if (mods && File.Exists(paused) && !IsSpare(paused)) Move(paused, on);
            }
        }

        /// Whether the core would load anything from its folders (LARP_NO_MODS is worth setting only then).
        public bool AnyInFolders() => List().Any(r => r.On && !r.Loader);

        /// A file taken out goes to mods\removidos\, never deleted.
        public void Remove(Row row) => Retire(row.Path);

        void Retire(string path)
        {
            var name = Path.GetFileName(path).Replace(Paused, "");
            var dir = Path.Combine(Folder, "removidos", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            for (int i = 2; File.Exists(Path.Combine(dir, name)); i++) dir = Regex.Replace(dir, @"( \d+)?$", " " + i);
            Move(path, Path.Combine(dir, name));
        }

        static void Move(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            if (File.Exists(to)) throw new IOException(L.T("Já existe um arquivo {0} no destino.", Path.GetFileName(to)));
            File.Move(from, to);
        }

        // ------------------------------------------------------------ adding

        /// Adds a .asi, a .dll or a mod's zip; the names of what it put in place.
        public List<string> Add(string path)
        {
            var done = new List<string>();
            if (IsMod(path))
            {
                var name = Path.GetFileName(path);
                if (Ours(name)) throw new IOException(L.T("{0} é um arquivo do próprio Vagenis580 e não pode ser trocado por um mod.", name));
                bool loader = Loaders.Contains(name, StringComparer.OrdinalIgnoreCase);
                var dir = Path.GetDirectoryName(Path.GetFullPath(path));
                // A file picked out of a mod's extracted package (mods\, with bin\ beside it) brings the
                // rest of it; any other brings the folder of its own name, where mods keep their data.
                bool package = Path.GetFileName(dir).Equals("mods", StringComparison.OrdinalIgnoreCase) && !dir.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
                var data = Path.Combine(dir, Path.GetFileNameWithoutExtension(name));
                var from = package ? dir : !loader && Directory.Exists(data) ? data : null;
                var all = from == null ? new string[0] : Directory.GetFiles(from, "*", SearchOption.AllDirectories);
                if (all.Length > 20000 || all.Sum(f => new FileInfo(f).Length) > MostBytes) throw new InvalidDataException(L.T("A pasta é grande demais para um mod."));
                Place(() => File.OpenRead(path), loader ? bin : Folder, name, done);
                foreach (var f in all.Where(f => !f.Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)))
                    Place(() => File.OpenRead(f), Folder, f.Substring(dir.Length + 1), done);
                if (package)
                    foreach (var l in Loaders.Select(l => Path.Combine(Path.GetDirectoryName(dir), "bin", l)).Where(File.Exists))
                        Place(() => File.OpenRead(l), bin, Path.GetFileName(l), done);
                return done;
            }
            using var zip = ZipFile.OpenRead(path);
            var files = new List<(string Name, ZipArchiveEntry Entry)>();
            long total = 0;
            foreach (var e in zip.Entries.Where(e => e.Name.Length > 0))
            {
                var name = e.FullName.Replace('\\', '/');
                if (name.Split('/').Any(p => p.Length == 0 || p == "." || p == ".." || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
                    throw new InvalidDataException(L.T("O zip tem um caminho estranho: {0}", e.FullName));
                if ((total += e.Length) > MostBytes || files.Count > 20000) throw new InvalidDataException(L.T("O zip é grande demais para um mod."));
                files.Add((name, e));
            }
            string Parent(string name) => name.Substring(0, name.LastIndexOf('/') + 1);
            string Leaf(string name) => name.Substring(name.LastIndexOf('/') + 1);
            string Top(Func<string, bool> of) => files.Select(f => f.Name).Where(of).OrderBy(n => n.Count(c => c == '/')).ThenBy(n => n.Length).FirstOrDefault();

            // Menyoo: its dxgi.dll beside the core would replace the one that translates to Vulkan, so it goes
            // where its own guide puts it for loaders like ours, mods\MenyooDX12.dll with menyooStuff\.
            var stuff = Top(n => ("/" + n).IndexOf("/menyooStuff/", StringComparison.OrdinalIgnoreCase) >= 0);
            var vise = Top(n => Leaf(n).Equals("vise_core.dll", StringComparison.OrdinalIgnoreCase));
            var mods = Top(n => Regex.IsMatch("/" + n, @"/mods/[^/]+\.(dll|asi)$", RegexOptions.IgnoreCase));
            if (stuff != null && mods == null)
            {
                var at = ("/" + stuff).IndexOf("/menyooStuff/", StringComparison.OrdinalIgnoreCase);
                var top = stuff.Substring(0, at);
                var dll = files.FirstOrDefault(f => f.Name.Equals(top + "dxgi.dll", StringComparison.OrdinalIgnoreCase) || f.Name.Equals(top + "MenyooDX12.dll", StringComparison.OrdinalIgnoreCase));
                if (dll.Entry == null) throw new InvalidDataException(L.T("Não achei o arquivo do Menyoo dentro do zip."));
                Place(dll.Entry.Open, Folder, "MenyooDX12.dll", done);
                foreach (var f in files.Where(f => f.Name.StartsWith(top + "menyooStuff/", StringComparison.OrdinalIgnoreCase))) Place(f.Entry.Open, Folder, f.Name.Substring(top.Length), done);
            }
            else if (vise != null)
            {
                var top = Parent(vise);
                var keep = new Regex(@"^(xinput1_4\.dll|vise_core\.dll|[^/]+\.ini|(profiles|plugins|scripts)/.*)$", RegexOptions.IgnoreCase);
                foreach (var f in files.Where(f => f.Name.StartsWith(top, StringComparison.Ordinal) && keep.IsMatch(f.Name.Substring(top.Length)))) Place(f.Entry.Open, bin, f.Name.Substring(top.Length), done);
            }
            else if (mods != null)
            {
                // The usual package: bin\ (its loader) and mods\, side by side.
                var top = Regex.Replace(Parent(mods), @"mods/$", "", RegexOptions.IgnoreCase);
                foreach (var f in files.Where(f => f.Name.StartsWith(top + "mods/", StringComparison.OrdinalIgnoreCase))) Place(f.Entry.Open, Folder, f.Name.Substring(top.Length + 5), done);
                foreach (var f in files.Where(f => Loaders.Any(l => f.Name.Equals(top + "bin/" + l, StringComparison.OrdinalIgnoreCase)))) Place(f.Entry.Open, bin, Leaf(f.Name), done);
            }
            else
            {
                var first = Top(n => IsMod(n) && !Ours(Leaf(n)));
                if (first == null) throw new InvalidDataException(L.T("Não há nenhum mod .asi ou .dll neste zip."));
                var top = Parent(first);
                foreach (var f in files.Where(f => f.Name.StartsWith(top, StringComparison.Ordinal)))
                {
                    var rel = f.Name.Substring(top.Length);
                    bool loader = Loaders.Contains(rel, StringComparer.OrdinalIgnoreCase);
                    Place(f.Entry.Open, loader ? bin : Folder, rel, done);
                }
            }
            if (done.Count == 0) throw new InvalidDataException(L.T("Não há nenhum mod .asi ou .dll neste zip."));
            return done;
        }

        /// The package's own files, or Windows' that go with them: never a mod's.
        static bool Ours(string name) =>
            Regex.IsMatch(name, @"^(d3d12|d3d12core|dxgi|d3d11|dittosr.*|amd_fidelityfx.*|msvcp\d.*|vcruntime\d.*|concrt\d.*)\.dll$", RegexOptions.IgnoreCase);

        /// One file into dir. Programs and scripts of a mod's installer stay out; a mod's settings already there stay.
        void Place(Func<Stream> open, string dir, string rel, List<string> done)
        {
            rel = rel.Replace('/', '\\');
            var name = Path.GetFileName(rel);
            if (Regex.IsMatch(name, @"\.(exe|bat|cmd|ps1|vbs|js|msi|scr|com|lnk|sh|reg)$", RegexOptions.IgnoreCase) || Ours(name)) return;
            var to = Path.GetFullPath(Path.Combine(dir, rel));
            if (!to.StartsWith(Path.GetFullPath(dir) + "\\", StringComparison.OrdinalIgnoreCase)) return;
            if (File.Exists(to) && name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) return;
            var part = to + ".parte";
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            using (var src = open()) using (var dst = File.Create(part)) src.CopyTo(dst);
            if (File.Exists(to)) { if (IsMod(name)) Retire(to); else File.Delete(to); }
            // The same mod, switched off: this one takes its place.
            var off = Path.Combine(Path.GetDirectoryName(to), Off, name);
            foreach (var old in new[] { off, off + Paused }) if (IsMod(name) && File.Exists(old)) Retire(old);
            File.Move(part, to);
            if (!rel.Contains("\\") && IsMod(name)) done.Add(name);
        }
    }
}
