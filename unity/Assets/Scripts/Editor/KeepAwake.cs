// Fabian 03.12.: Mac wach halten, solange Claude über Nacht testet (caffeinate, endet von selbst).
using UnityEditor;

namespace LunarCleanup.EditorTools
{
    public static class KeepAwake
    {
        [MenuItem("Lunar Cleanup/Mac 10 Stunden wach halten")]
        public static void Run()
        {
            try { System.Diagnostics.Process.Start("/usr/bin/caffeinate", "-dimsu -t 36000"); UnityEngine.Debug.Log("Lunar Cleanup: Mac bleibt 10 h wach (caffeinate)"); }
            catch (System.Exception e) { UnityEngine.Debug.LogError("caffeinate: " + e.Message); }
        }
    }
}
