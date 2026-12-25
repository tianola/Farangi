using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What the screen needs from the game, whether it runs here or in a friend's house.</summary>
    public interface IGorgeLink
    {
        GorgeGame Game { get; } string Me { get; } bool Alone { get; } string Trouble { get; }
        void Step(GorgeInput input); void Do(GorgeAct act, Action<GorgeReply> then); List<GorgeEvent> Take(); void Close();
    }

    /// <summary>The whole game inside this program. It needs no connection and saves by itself.</summary>
    public sealed class GorgeAlone : IGorgeLink
    {
        public const string Key = "home"; private const float Every = 20f;
        private readonly GorgeSave _save; private float _since; private int _day;
        public GorgeGame Game { get; } public string Me => Key; public bool Alone => true; public string Trouble { get; private set; }

        public GorgeAlone(string path, string name)
        {
            _save = new GorgeSave(path, s => JsonUtility.ToJson(s), t => JsonUtility.FromJson<GorgeState>(t)); var from = _save.Load(out var state);
            if (from == GorgeSave.From.Newer) { Trouble = "Η αποθήκευση είναι από πιο καινούρια έκδοση του παιχνιδιού. Δεν την πείραξα, οπότε σήμερα δεν αποθηκεύεται τίποτα."; _save = null; }
            else if (from == GorgeSave.From.Copy) Trouble = "Η τελευταία αποθήκευση είχε χαλάσει. Συνεχίζεις από την προηγούμενη."; else if (from == GorgeSave.From.Broken) Trouble = "Η αποθήκευση δεν διαβάζεται. Την κράτησα στην άκρη και ξεκινάς από την αρχή.";
            Game = new GorgeGame(state ?? GorgeGame.Fresh((uint)Environment.TickCount | 1u)); Game.Join(Key, name); _day = Game.State.day;
        }

        public void Step(GorgeInput input) { Game.Input(Key, input); Game.Step(); _since += GorgeGame.Tick; if (_since > Every || Game.State.day != _day) Save(); }
        public void Do(GorgeAct act, Action<GorgeReply> then) { var r = Game.Do(Key, act); then?.Invoke(r); }
        public List<GorgeEvent> Take() { var e = new List<GorgeEvent>(Game.Events); Game.Events.Clear(); return e; }
        public void Save()
        {
            _since = 0f; _day = Game.State.day; if (_save == null) return;
            var began = GorgeCost.Begin(); try { _save.Store(Game.State); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Trouble = "Δεν μπόρεσα να αποθηκεύσω: " + e.Message; Debug.LogWarning(e); }
            GorgeCost.End("save", began);
        }
        public void Close() => Save();
    }
}
