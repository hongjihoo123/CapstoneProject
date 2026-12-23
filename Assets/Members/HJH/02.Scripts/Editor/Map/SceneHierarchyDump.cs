using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HJH.EditorTools.Map
{
    public static class SceneHierarchyDump
    {
        private const string CrystalPath = "Assets/Members/HJH/01.Scene/Map_Crystal_Normal.unity";

        [MenuItem("HJH/맵/진단/씬 계층 덤프")]
        private static void DumpActive() => Dump(SceneManager.GetActiveScene());

        [MenuItem("HJH/맵/진단/수정맵 계층 덤프")]
        private static void DumpCrystal()
        {
            var already = SceneManager.GetSceneByPath(CrystalPath);
            if (already.isLoaded) { Dump(already); return; }
            var s = EditorSceneManager.OpenScene(CrystalPath, OpenSceneMode.Additive);
            Dump(s);
            EditorSceneManager.CloseScene(s, true);
        }

        private static void Dump(Scene scene)
        {
            var sb = new StringBuilder();
            sb.AppendLine(scene.path);
            foreach (var root in scene.GetRootGameObjects())
                Write(root.transform, 0, sb);
            var path = Path.Combine(Directory.GetCurrentDirectory(), "Captures", "_hierarchy.txt");
            File.WriteAllText(path, sb.ToString());
            Debug.Log("[SceneHierarchyDump] " + path);
        }

        private static void Write(Transform t, int depth, StringBuilder sb)
        {
            var go = t.gameObject;
            var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
            bool prefabRoot = src != null && PrefabUtility.IsOutermostPrefabInstanceRoot(go);
            sb.Append(' ', depth * 2).Append(go.name)
              .Append("  pos=").Append(t.position.ToString("F1"))
              .Append(" rot=").Append(t.eulerAngles.ToString("F0"))
              .Append(" scl=").Append(t.localScale.ToString("F2"))
              .Append(" childs=").Append(t.childCount);
            if (!go.activeSelf) sb.Append(" (off)");
            if (prefabRoot) sb.Append(" [P:").Append(AssetDatabase.GetAssetPath(src)).Append(']');
            foreach (var c in go.GetComponents<Component>())
                if (c != null && !(c is Transform)) sb.Append(' ').Append(c.GetType().Name);
            sb.AppendLine();
            if (prefabRoot && depth > 0) return;
            foreach (Transform c in t) Write(c, depth + 1, sb);
        }
    }
}
