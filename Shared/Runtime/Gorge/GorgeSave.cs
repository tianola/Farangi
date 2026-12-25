using System;
using System.IO;
using System.Text;

namespace StorybookFarm.Gorge
{
    /// <summary>The save on disk. At every moment either the file or the copy beside it is whole.</summary>
    public sealed class GorgeSave
    {
        public enum From { Nothing, File, Copy, Broken, Newer }
        private readonly string _path; private readonly Func<GorgeState, string> _write; private readonly Func<string, GorgeState> _read;
        public string Copy => _path + ".bak"; private string Half => _path + ".new";

        // Unity and the server read JSON with different tools, so each brings its own.
        public GorgeSave(string path, Func<GorgeState, string> write, Func<string, GorgeState> read) { _path = Path.GetFullPath(path); _write = write; _read = read; }

        public void Store(GorgeState state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)); var bytes = new UTF8Encoding(false).GetBytes(_write(state));
            using (var f = new FileStream(Half, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(bytes, 0, bytes.Length); f.Flush(true); }
            if (File.Exists(_path) && Try(_path, out _) == From.File) { File.Delete(Copy); File.Move(_path, Copy); } else File.Delete(_path); // a broken file never replaces the good copy
            File.Move(Half, _path);
        }

        /// <summary>The newest whole save. A broken one is put aside, never thrown away. A save from a newer game is left alone.</summary>
        public From Load(out GorgeState state)
        {
            var first = Try(_path, out state); if (first == From.File || first == From.Newer) return first; var second = Try(Copy, out state);
            if (first == From.Broken) { var n = 1; while (File.Exists(_path + ".broken" + n)) n++; File.Move(_path, _path + ".broken" + n); }
            return second == From.File ? From.Copy : second == From.Newer ? From.Newer : first;
        }

        private From Try(string path, out GorgeState state)
        {
            state = null; string text; try { text = File.ReadAllText(path); } catch (FileNotFoundException) { return From.Nothing; } catch (DirectoryNotFoundException) { return From.Nothing; }
            GorgeState s; try { s = _read(text); } catch (Exception) { return From.Broken; }
            if (s == null || s.version < 1) return From.Broken; if (s.version > GorgeState.Current) return From.Newer;
            if (s.day < 1 || s.coins < 0 || s.debt == null || s.players == null || s.chest == null || s.beds == null || s.players.Exists(p => p?.body == null || string.IsNullOrEmpty(p.key))) return From.Broken; state = s; return From.File;
        }
    }
}
