using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HJH.EditorTools
{
    public static class HudDumpMenu
    {
        [MenuItem("HJH/UI/HUD 구조 덤프")]
        private static void Dump()
        {
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab");
            var sb = new StringBuilder();
            Walk(root.transform, 0, sb);
            PrefabUtility.UnloadPrefabContents(root);
            File.WriteAllText("Captures/_hud_dump.txt", sb.ToString());
        }

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            string extra = "";
            if (t.TryGetComponent(out TMP_Text text)) extra += $" T='{text.text}' f={(text.font != null ? text.font.name : "-")}";
            if (t.TryGetComponent(out Image img)) extra += $" I={(img.sprite != null ? img.sprite.name : "-")}";
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " [off]")}{extra}");
            foreach (Transform c in t) Walk(c, depth + 1, sb);
        }
    }
}
