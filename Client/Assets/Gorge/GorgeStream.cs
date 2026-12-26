using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StorybookFarm.Gorge
{
    /// <summary>Brings the scene of a level before anybody can see into it and puts it away when everybody on this screen is far from it again.</summary>
    public sealed class GorgeStream : MonoBehaviour
    {
        [Serializable] public struct Piece { public string Level, Scene; public float Near; }
        private const float Further = 25f; public Piece[] Pieces = new Piece[0]; private readonly Dictionary<string, GorgeLevelView> _here = new Dictionary<string, GorgeLevelView>(); private readonly HashSet<string> _busy = new HashSet<string>(), _lost = new HashSet<string>(); // lost: its scene cannot be opened, and nobody may wait for it in the dark

        private static float Away(GorgeGame game, string level, P3 at) { foreach (var l in game.Place.Levels) if (l.Id == level) return game.Place.Away(l, at); return float.MaxValue; }

        // The scenes are made, not kept, so the list of the project does not know them. The editor opens them by their place, the built game by name.
        private static AsyncOperation Open(string scene)
        {
#if UNITY_EDITOR
            var path = "Assets/Gorge/Scene/Levels/" + scene + ".unity"; return System.IO.File.Exists(path) ? UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive)) : null;
#else
            return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
#endif
        }

        /// <summary>False while something is still loading that somebody at this place would stand in.</summary>
        public bool Ready(GorgeGame game, P3 at) { foreach (var p in Pieces) if (!_here.ContainsKey(p.Level) && !_lost.Contains(p.Level) && Away(game, p.Level, at) < 1f) return false; return true; }
        public GorgeLevelView View(string level) => _here.TryGetValue(level, out var v) ? v : null;

        public void Tick(GorgeLook look, GorgeGame game, P3 body, P3 eye)
        {
            foreach (var p in Pieces)
            {
                if (_busy.Contains(p.Level) || _lost.Contains(p.Level)) continue; var away = Mathf.Min(Away(game, p.Level, body), Away(game, p.Level, eye)); if (_here.TryGetValue(p.Level, out var view)) { if (away < p.Near + Further) continue; _busy.Add(p.Level); _here.Remove(p.Level); look.Remove(view); var gone = SceneManager.UnloadSceneAsync(p.Scene); var name = p.Level; if (gone == null) _busy.Remove(name); else gone.completed += _ => { _busy.Remove(name); if (Application.isMobilePlatform) Resources.UnloadUnusedAssets(); }; continue; }
                if (away > p.Near) continue; var piece = p; _busy.Add(p.Level); var load = Open(p.Scene); if (load == null) { _busy.Remove(p.Level); _lost.Add(p.Level); Debug.LogError("[Gorge] no scene " + p.Scene); continue; }
                load.completed += _ =>
                {
                    _busy.Remove(piece.Level); if (look == null) return; foreach (var root in SceneManager.GetSceneByName(piece.Scene).GetRootGameObjects()) if (root.TryGetComponent<GorgeLevelView>(out var v)) { _here[piece.Level] = v; look.Add(v); Debug.Log("[Gorge] here now: " + piece.Level); return; } Debug.LogError("[Gorge] nothing leads the scene " + piece.Scene); _lost.Add(piece.Level);
                };
            }
        }
    }
}
