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
        private const float Further = 25f; public Piece[] Pieces = new Piece[0]; private readonly Dictionary<string, GorgeLevelView> _here = new Dictionary<string, GorgeLevelView>(); private readonly HashSet<string> _busy = new HashSet<string>();

        private static float Away(GorgeGame game, string level, P3 at) { foreach (var l in game.Place.Levels) if (l.Id == level) return game.Place.Away(l, at); return float.MaxValue; }

        /// <summary>False while something is still loading that somebody at this place would stand in.</summary>
        public bool Ready(GorgeGame game, P3 at) { foreach (var p in Pieces) if (!_here.ContainsKey(p.Level) && Away(game, p.Level, at) < 1f) return false; return true; }
        public GorgeLevelView View(string level) => _here.TryGetValue(level, out var v) ? v : null;

        public void Tick(GorgeLook look, GorgeGame game, P3 body, P3 eye)
        {
            foreach (var p in Pieces)
            {
                if (_busy.Contains(p.Level)) continue; var away = Mathf.Min(Away(game, p.Level, body), Away(game, p.Level, eye)); if (_here.TryGetValue(p.Level, out var view)) { if (away < p.Near + Further) continue; _busy.Add(p.Level); _here.Remove(p.Level); look.Remove(view); var gone = SceneManager.UnloadSceneAsync(p.Scene); var name = p.Level; if (gone == null) _busy.Remove(name); else gone.completed += _ => { _busy.Remove(name); if (Application.isMobilePlatform) Resources.UnloadUnusedAssets(); }; continue; }
                if (away > p.Near) continue; var piece = p; _busy.Add(p.Level); var load = SceneManager.LoadSceneAsync(p.Scene, LoadSceneMode.Additive); if (load == null) { Debug.LogError("[Gorge] no scene " + p.Scene); continue; } // it stays busy, so that this is said once
                load.completed += _ =>
                {
                    _busy.Remove(piece.Level); if (look == null) return; foreach (var root in SceneManager.GetSceneByName(piece.Scene).GetRootGameObjects()) if (root.TryGetComponent<GorgeLevelView>(out var v)) { _here[piece.Level] = v; look.Add(v); Debug.Log("[Gorge] here now: " + piece.Level); return; } Debug.LogError("[Gorge] nothing leads the scene " + piece.Scene); _busy.Add(piece.Level);
                };
            }
        }
    }
}
