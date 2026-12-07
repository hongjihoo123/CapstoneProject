using Assets.Members.HJH._02.Scripts.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HJH.EditorTools
{
    public static class HudDeclutterMenu
    {
        private const string Rig = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";

        [MenuItem("HJH/UI/HUD 텍스트 정리 (12-07)")]
        private static void Run()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                Quest(root.GetComponentInChildren<KillQuestHud>(true));
                SoftPlates(root);
                ComboListRows(root);
                HideEmptyPips(root);
                PrefabUtility.SaveAsPrefabAsset(root, Rig);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Quest(KillQuestHud quest)
        {
            if (quest == null) return;
            Transform desc = quest.transform.Find("Description");
            if (desc != null) desc.gameObject.SetActive(false);
            var rect = (RectTransform)quest.transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, 52f);
        }

        // SoD: timer sits almost plateless over the scene, objective box is a translucent dark plate.
        private static void SoftPlates(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Sod_Back" && t.parent.name == "StageTimerHud" && t.TryGetComponent(out Image back))
                    back.color = new Color(1f, 1f, 1f, 0.4f);
                else if (t.name == "Panel" && t.parent.name == "KillQuestHud" && t.TryGetComponent(out Image panel))
                    panel.color = new Color(1f, 1f, 1f, 0.7f);
            }
        }

        private static void ComboListRows(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "RowTemplate") continue;
                Transform name = t.Find("Name");
                if (name != null) name.gameObject.SetActive(false);
            }
        }

        private static void HideEmptyPips(GameObject root)
        {
            foreach (ComboUI ui in root.GetComponentsInChildren<ComboUI>(true))
            {
                var so = new SerializedObject(ui);
                SerializedProperty off = so.FindProperty("pipOff");
                if (off == null) continue;
                Color c = off.colorValue;
                c.a = 0f;
                off.colorValue = c;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Pip_") || !t.TryGetComponent(out Image img)) continue;
                Color c = img.color;
                c.a = 0f;
                img.color = c;
            }
        }
    }
}
