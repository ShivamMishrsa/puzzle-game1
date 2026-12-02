using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ColorGateBlast
{
    /// <summary>
    /// Web build only: tells the landing page (docs/index.html) which level the player is on and which world it belongs to,
    /// so its Play button can say "Play level 62" / "World 7: Typewriter Town". Does nothing on Android and in the editor.
    /// </summary>
    public static class WebBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CgbSaveProgress(int level, int total, string world);
#endif

        /// <param name="reached">The next level to play (total + 1 once every level is beaten).</param>
        public static void SaveProgress(int reached, int total)
        {
            if (total <= 0) return;
            int level = Mathf.Clamp(reached, 1, total + 1);
            int world = (Mathf.Min(level, total) - 1) / 10;
            string name = "World " + (world + 1) + ": " + MapScreen.WorldName(world);
#if UNITY_WEBGL && !UNITY_EDITOR
            try { CgbSaveProgress(level, total, name); } catch (System.Exception) { }
#endif
        }
    }
}
