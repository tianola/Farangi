using System.Collections.Generic;
using System.Linq;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Reads a recording of a development build and says which functions the slowest frames were in: -executeMethod StorybookFarm.Gorge.GorgeProfile.Read -gorgeRecording file.</summary>
    public static class GorgeProfile
    {
        public static void Read()
        {
            var a = System.Environment.GetCommandLineArgs(); var file = a[System.Array.IndexOf(a, "-gorgeRecording") + 1]; UnityEditor.EditorPrefs.SetInt("Profiler.MaxFrameHistory", 2000); ProfilerDriver.ClearAllFrames(); if (!ProfilerDriver.LoadProfile(file, false)) throw new System.IO.IOException(file);
            var slow = new List<(float ms, int frame)>(); for (var f = Mathf.Max(0, ProfilerDriver.firstFrameIndex); f <= ProfilerDriver.lastFrameIndex; f++) using (var raw = ProfilerDriver.GetRawFrameDataView(f, 0)) if (raw.valid) slow.Add((raw.frameTimeMs, f));
            Debug.Log($"[Gorge] recording {file}, {slow.Count} frames"); foreach (var (ms, frame) in slow.OrderByDescending(s => s.ms).Take(6))
            {
                using var view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false); Debug.Log($"[Gorge] frame {frame} {ms:0} ms"); Down(view, view.GetRootItemID(), 0);
            }
        }

        private static void Down(HierarchyFrameDataView view, int id, int deep)
        {
            if (deep > 14) return; var under = new List<int>(); view.GetItemChildren(id, under); foreach (var c in under.OrderByDescending(c => view.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime)).Take(3))
            {
                var ms = view.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime); if (ms < 6f) continue; Debug.Log($"[Gorge] {new string('.', deep)}{view.GetItemName(c)} {ms:0.0} ms, itself {view.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnSelfTime):0.0}"); Down(view, c, deep + 1);
            }
        }
    }
}
