#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HJH.CaptureTool
{
    internal static class UiOpenHook
    {
        private const string Flag = "Captures/_open_ui.txt";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!File.Exists(Flag))
                return;
            string[] lines = File.ReadAllText(Flag).Split('\n');
            string type = lines[0].Trim();
            string method = lines.Length > 1 ? lines[1].Trim() : "Open";
            double at = EditorApplication.timeSinceStartup + 2.4;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!Application.isPlaying)
                {
                    EditorApplication.update -= tick;
                    return;
                }
                if (EditorApplication.timeSinceStartup < at)
                    return;
                EditorApplication.update -= tick;
                foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (mb != null && mb.GetType().Name == type)
                    {
                        mb.GetType().GetMethod(method)?.Invoke(mb, null);
                        Time.timeScale = 1f;
                        break;
                    }
                }
            };
            EditorApplication.update += tick;
        }
    }
}
#endif
