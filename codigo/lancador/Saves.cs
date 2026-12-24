// Vagenis580: the starting points ("Começar em") and the player's own saves.
// Copyright (C) 2026 Vagenis580 / larp RX 580 port. GPL-3.0-or-later (see licencas\).
//
// The game reads one folder of saves (Live). Each starting point is a folder of saves\:
//   saves\<name>\original\   the point as it was added; never written again
//   saves\<name>\atual\      how far the player got from it, while another point is in the game
//   saves\copias\<date>\     a copy made before every change
//   saves\partida.txt        which point is in the game (ativa) and which the next match uses (escolhida)
// "inicio" (a new game) and "meu-jogo" (the saves that were there before) have no original.
// A swap builds the new folder in saves\troca\ and then renames twice, so a power cut leaves either
// the old saves or the new ones whole; Recover finishes or undoes it on the next start.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LarpRx580
{
    sealed class SaveStore
    {
        public const string NewGame = "inicio", Mine = "meu-jogo";
        const long MostBytes = 256L << 20;
        static readonly string[] Reserved = { "copias", "troca", NewGame, Mine };
        static readonly Regex Slot = new Regex(@"^(SARC\d{4})(~[0-9a-f]{16})?$", RegexOptions.IgnoreCase);

        public readonly string Library, Live;
        public string Active { get; private set; }
        public string Chosen { get; private set; }
        readonly Func<bool> gameOpen;

        public sealed class Info { public string Title; public DateTime? When; public int Count; }

        public SaveStore(string root, string titleId, Func<bool> gameOpen)
        {
            this.gameOpen = gameOpen;
            Library = Path.Combine(root, "saves");
            Live = Path.Combine(root, "data", titleId, "saves", "0009000000000001", "00000000-0000-0000-0000-0000" + titleId.ToLowerInvariant());
            ReadState();
            if (!gameOpen()) try { Recover(); } catch (Exception) { }
        }

        public string Copies => Path.Combine(Library, "copias");
        string Swap => Path.Combine(Library, "troca");
        string StateFile => Path.Combine(Library, "partida.txt");
        string Original(string id) => Path.Combine(Library, id, "original");
        string Parked(string id) => Path.Combine(Library, id, "atual");

        // ------------------------------------------------------------ state

        void ReadState()
        {
            var v = ReadPairs(StateFile);
            v.TryGetValue("ativa", out var active);
            v.TryGetValue("escolhida", out var chosen);
            Active = Known(active) ? active : Slots(Live).Any() ? Mine : NewGame;
            Chosen = Known(chosen) ? chosen : Active;
        }

        bool Known(string id) => id != null && (id == NewGame || id == Mine || ValidName(id) && Directory.Exists(Path.Combine(Library, id)));

        static Dictionary<string, string> ReadPairs(string file)
        {
            var v = new Dictionary<string, string>();
            try
            {
                foreach (var line in File.ReadAllLines(file))
                {
                    var at = line.IndexOf('=');
                    if (at > 0) v[line.Substring(0, at).Trim()] = line.Substring(at + 1).Trim();
                }
            }
            catch (Exception) { }
            return v;
        }

        void WriteState()
        {
            Directory.CreateDirectory(Library);
            File.WriteAllText(StateFile, "ativa = " + Active + "\r\nescolhida = " + Chosen + "\r\n", new UTF8Encoding(false));
        }

        public void Choose(string id) { Chosen = id; WriteState(); }

        /// The starting points, in the list's order.
        public List<string> Entries()
        {
            var ids = new List<string> { NewGame };
            if (Active == Mine || Directory.Exists(Parked(Mine))) ids.Add(Mine);
            if (Directory.Exists(Library))
                ids.AddRange(Directory.GetDirectories(Library).Select(Path.GetFileName)
                    .Where(n => !Reserved.Contains(n, StringComparer.OrdinalIgnoreCase) && Directory.Exists(Original(n)))
                    .OrderBy(Percent).ThenBy(n => n, StringComparer.CurrentCultureIgnoreCase));
            return ids;
        }

        /// "37%, capítulo 2" goes by how far the story is; names without a figure come first.
        static int Percent(string name)
        {
            var m = Regex.Match(name, @"^(\d{1,3})%");
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }

        string Where(string id) => id == Active ? Live : Directory.Exists(Parked(id)) ? Parked(id) : Original(id);

        public static bool HasOriginal(string id) => id != Mine;

        // ------------------------------------------------------------ reading saves

        static IEnumerable<string> Slots(string dir) =>
            Directory.Exists(dir) ? Directory.GetDirectories(dir).Where(d => Slot.IsMatch(Path.GetFileName(d))) : Enumerable.Empty<string>();

        /// The newest save of a point: the game's own title of it, and when it was made.
        public Info Read(string id)
        {
            var info = new Info();
            uint newest = 0;
            foreach (var slot in Slots(Where(id)))
            {
                try
                {
                    var version = Newest(slot);
                    if (version == null) continue;
                    info.Count++;
                    var head = File.ReadAllBytes(Path.Combine(version, "1")); // the game's "Save Game Header"
                    if (head.Length < 0x28) continue;
                    var when = BitConverter.ToUInt32(head, 0x10);
                    if (when < newest) continue;
                    newest = when;
                    var end = 0x24;
                    while (end + 1 < head.Length && (head[end] != 0 || head[end + 1] != 0)) end += 2;
                    info.Title = Encoding.Unicode.GetString(head, 0x24, end - 0x24);
                    info.When = when > 1500000000 ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(when).ToLocalTime() : (DateTime?)null;
                }
                catch (Exception) { }
            }
            return info;
        }

        /// The newest complete version of a slot, by the core's own rule (xgamesave.rs `current`), or null.
        static string Newest(string slot) =>
            Directory.GetDirectories(slot)
                .Where(d => Regex.IsMatch(Path.GetFileName(d), @"^v[1-9]\d{0,17}$"))
                .OrderByDescending(d => long.Parse(Path.GetFileName(d).Substring(1)))
                .FirstOrDefault(d => Complete(d, Path.GetFileName(slot)));

        static bool Complete(string version, string slot)
        {
            var file = Path.Combine(version, "manifest");
            if (!File.Exists(file)) return false;
            var bytes = File.ReadAllBytes(file);
            var names = new List<string>();
            for (long at = 0; at < bytes.Length;)
            {
                if (at + 4 > bytes.Length) return false;
                long n = BitConverter.ToUInt32(bytes, (int)at);
                if (at + 4 + n > bytes.Length) return false;
                names.Add(Encoding.UTF8.GetString(bytes, (int)at + 4, (int)n));
                at += 4 + n;
            }
            if (names.Count < 2 || !FolderOf(names[0]).Equals(slot, StringComparison.OrdinalIgnoreCase)) return false;
            var count = Path.Combine(version, "blobs");
            if (File.Exists(count) && !File.ReadAllBytes(count).SequenceEqual(BitConverter.GetBytes((uint)(names.Count - 2)))) return false;
            return Enumerable.Range(0, names.Count - 2).All(i => File.Exists(Path.Combine(version, i.ToString())));
        }

        /// The folder the core gives a slot: its name, then a 64-bit FNV-1a hash of it.
        static string FolderOf(string name)
        {
            ulong h = 0xcbf29ce484222325;
            foreach (var b in Encoding.UTF8.GetBytes(name)) h = unchecked((h ^ b) * 0x100000001b3);
            return name + "~" + h.ToString("x16");
        }

        // ------------------------------------------------------------ changing the game's saves

        void NeedClosed()
        {
            if (gameOpen()) throw new IOException(L.T("Feche o jogo antes de mexer nos saves."));
        }

        /// Puts the chosen point in the game, before a match. True when something changed.
        public bool Apply()
        {
            if (Chosen == Active) return false;
            NeedClosed();
            Recover();
            var from = Directory.Exists(Parked(Chosen)) ? Parked(Chosen) : Original(Chosen);
            if (Chosen != NewGame && !Slots(from).Any()) throw new IOException(L.T("Não achei os saves de \"{0}\".", Label(Chosen)));
            CopyLive(Active);
            Put(from, Chosen, Parked(Active));
            return true;
        }

        /// Takes a point back to how it was added; what was played from it goes to saves\copias\.
        public void Restart(string id)
        {
            if (!HasOriginal(id)) return;
            NeedClosed();
            Recover();
            if (id == Active) Put(Original(id), id, NewCopy(id));
            else if (Directory.Exists(Parked(id))) MoveTo(Parked(id), NewCopy(id));
        }

        /// The game's saves become `from`'s; the ones there move to `old`.
        void Put(string from, string id, string old)
        {
            var next = Path.Combine(Swap, "novo");
            if (Directory.Exists(next)) Directory.Delete(next, true);
            Directory.CreateDirectory(next);
            if (Directory.Exists(from)) CopyTree(from, next);
            // The game's settings stay, and its other records unless the point brings its own.
            if (Directory.Exists(Live))
                foreach (var dir in Directory.GetDirectories(Live))
                {
                    var name = Path.GetFileName(dir);
                    bool settings = name.StartsWith("SettingsProfile", StringComparison.OrdinalIgnoreCase);
                    if (Slot.IsMatch(name) || name.EndsWith(".gone") || (id == NewGame && !settings)) continue;
                    var to = Path.Combine(next, name);
                    if (Directory.Exists(to)) { if (!settings) continue; Directory.Delete(to, true); }
                    CopyTree(dir, to);
                }
            File.WriteAllText(Path.Combine(Swap, "para.txt"), "ativa = " + id + "\r\ndestino = " + old + "\r\n", new UTF8Encoding(false));
            var was = Path.Combine(Swap, "velho");
            Directory.CreateDirectory(Path.GetDirectoryName(Live));
            if (Directory.Exists(Live)) Directory.Move(Live, was);
            else Directory.CreateDirectory(was);
            try { Directory.Move(next, Live); }
            catch (Exception) { Directory.Move(was, Live); File.Delete(Path.Combine(Swap, "para.txt")); throw; }
            Finish(id, old);
        }

        void Finish(string id, string old)
        {
            var was = Active;
            Active = id;
            if (Chosen == was) Chosen = id;
            WriteState();
            MoveTo(Path.Combine(Swap, "velho"), old);
            File.Delete(Path.Combine(Swap, "para.txt"));
        }

        /// A swap cut short: finished if the new saves are in place, undone if they are not.
        void Recover()
        {
            var was = Path.Combine(Swap, "velho");
            if (!Directory.Exists(was)) return;
            var plan = ReadPairs(Path.Combine(Swap, "para.txt"));
            if (!Directory.Exists(Live)) { Directory.Move(was, Live); return; }
            if (plan.TryGetValue("ativa", out var id) && plan.TryGetValue("destino", out var old) &&
                Path.GetFullPath(old).StartsWith(Path.GetFullPath(Library) + "\\", StringComparison.OrdinalIgnoreCase))
                Finish(id, old);
            else MoveTo(was, NewCopy("troca"));
        }

        static void MoveTo(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            // What is there was left by an earlier swap, and saves\copias\ has it too.
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.Move(from, to);
        }

        string NewCopy(string id)
        {
            var name = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + " " + id;
            var dir = Path.Combine(Copies, name);
            for (int i = 2; Directory.Exists(dir); i++) dir = Path.Combine(Copies, name + " " + i);
            Directory.CreateDirectory(Copies);
            return dir;
        }

        void CopyLive(string id) { if (Directory.Exists(Live)) CopyTree(Live, NewCopy(id)); }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from))
            {
                var target = Path.Combine(to, Path.GetFileName(file));
                File.Copy(file, target);
                if (new FileInfo(target).Length != new FileInfo(file).Length) throw new IOException(L.T("A cópia de {0} saiu incompleta.", Path.GetFileName(file)));
            }
            foreach (var dir in Directory.GetDirectories(from)) CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)));
        }

        // ------------------------------------------------------------ adding and removing points

        public static string Label(string id) => id == NewGame ? L.T("Início do jogo") : id == Mine ? L.T("Meu jogo") : L.T(id);

        public static bool ValidName(string name) =>
            name != null && name.Length > 0 && name.Length <= 60 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
            name == name.Trim() && !name.EndsWith(".") && !name.StartsWith(".") &&
            !Regex.IsMatch(name, @"^(con|prn|aux|nul|com\d|lpt\d)(\..*)?$", RegexOptions.IgnoreCase);

        public bool Free(string name) => !Reserved.Contains(name, StringComparer.OrdinalIgnoreCase) && !Directory.Exists(Path.Combine(Library, name));

        /// The saves in the game now, kept as a point to start from.
        public void KeepNow(string name)
        {
            NeedClosed();
            Add(name, to => { foreach (var slot in Slots(Live)) CopyTree(slot, Path.Combine(to, Path.GetFileName(slot))); });
        }

        /// A downloaded save: a zip, or a folder, with SARC… folders somewhere in it. Nothing else is taken from it.
        public void Import(string path, string name)
        {
            Add(name, to =>
            {
                if (Directory.Exists(path))
                {
                    var root = path.TrimEnd('\\', '/');
                    if (Slot.IsMatch(Path.GetFileName(root))) root = Path.GetDirectoryName(root);
                    Take(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                        .Select(f => (f.Substring(root.Length + 1), new FileInfo(f).Length, (Func<Stream>)(() => File.OpenRead(f)))), to);
                }
                else
                    using (var zip = ZipFile.OpenRead(path))
                        Take(zip.Entries.Where(e => e.Name.Length > 0)
                            .Select(e => (e.FullName, e.Length, (Func<Stream>)e.Open)).ToList(), to);
            });
        }

        void Add(string name, Action<string> fill)
        {
            if (!ValidName(name) || !Free(name)) throw new IOException(L.T("Escolha outro nome."));
            var temp = Path.Combine(Swap, "entrada");
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            Directory.CreateDirectory(temp);
            try
            {
                fill(temp);
                foreach (var slot in Slots(temp).ToList())
                    if (Newest(slot) == null && !OldLayout(slot)) Directory.Delete(slot, true);
                if (!Slots(temp).Any()) throw new InvalidDataException(L.T("Não há nenhum save completo do jogo (pastas SARC…) aí dentro."));
                Directory.CreateDirectory(Path.Combine(Library, name));
                Directory.Move(temp, Original(name));
            }
            finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
        }

        /// A slot of older cores: the files right in it, without versions. The core converts it when it opens it.
        static bool OldLayout(string slot) => !Path.GetFileName(slot).Contains("~") && Directory.GetFiles(slot).Any(f => new FileInfo(f).Length > 0);

        static void Take(IEnumerable<(string Name, long Length, Func<Stream> Open)> files, string to)
        {
            // Where the slots are: <parent>/<slot>/v<N>/<file>, or <parent>/<slot>/<file> in the old layout.
            var found = new List<(string Parent, string Slot, string[] Tail, Func<Stream> Open)>();
            long total = 0;
            foreach (var (name, length, open) in files)
            {
                var parts = name.Replace('\\', '/').Split('/');
                var at = Array.FindIndex(parts, p => Slot.IsMatch(p));
                if (at < 0) continue;
                var rest = parts.Skip(at + 1).ToArray();
                bool version = rest.Length == 2 && Regex.IsMatch(rest[0], @"^v[1-9]\d{0,17}$") && Regex.IsMatch(rest[1], @"^(\d{1,3}|manifest|blobs)$");
                bool old = rest.Length == 1 && Regex.IsMatch(rest[0], @"^(\.display|[A-Za-z0-9_%-]{1,120})$");
                if (!version && !old) continue;
                total += length;
                if (total > MostBytes || found.Count > 5000) throw new InvalidDataException(L.T("Grande demais para ser um save."));
                found.Add((string.Join("/", parts.Take(at)), parts[at], rest, open));
            }
            if (found.Count == 0) return;
            // Several sets of saves in one download: the one with most slots.
            var set = found.GroupBy(f => f.Parent).OrderByDescending(g => g.Select(f => f.Slot).Distinct().Count()).First();
            long left = MostBytes;
            foreach (var f in set)
            {
                var slot = Slot.Match(f.Slot).Groups[1].Value.ToUpperInvariant();
                var dir = Path.Combine(to, f.Tail.Length == 2 ? FolderOf(slot) : slot);
                if (f.Tail.Length == 2) dir = Path.Combine(dir, f.Tail[0]);
                Directory.CreateDirectory(dir);
                using var src = f.Open();
                using var dst = File.Create(Path.Combine(dir, f.Tail[f.Tail.Length - 1]));
                var buffer = new byte[1 << 16];
                int n;
                while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if ((left -= n) < 0) throw new InvalidDataException(L.T("Grande demais para ser um save."));
                    dst.Write(buffer, 0, n);
                }
            }
        }

        /// Takes a point off the list: its folder goes to saves\copias\.
        public void Remove(string id)
        {
            if (id == NewGame || id == Mine || id == Active) throw new IOException(L.T("Este ponto está em uso no jogo. Escolha outro, inicie uma partida e depois remova."));
            var to = NewCopy(id);
            Directory.Move(Path.Combine(Library, id), to);
            if (Chosen == id) Chosen = Active;
            WriteState();
        }
    }
}
