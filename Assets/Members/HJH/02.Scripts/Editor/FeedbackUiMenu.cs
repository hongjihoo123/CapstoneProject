using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.Tutorial;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.ElementsSystem;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HJH.EditorTools
{
    public static class FeedbackUiMenu
    {
        private const string Rig = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string PickScene = "Assets/Members/HJH/01.Scene/CharacterPick.unity";
        private const string Ui = "Assets/Members/HJH/05.Data/Prefab/UI/";
        private const string Tree = "Assets/Members/HJH/05.Data/Enchant/EnchantTree_Gunner.asset";
        private const string Steps = "Assets/Members/HJH/05.Data/Resources/HJH/Tutorial/Steps";
        private const string DummyGuid = "0815539c67f3eac4ab03a20fca2aeb96";

        private static readonly Dictionary<string, string> Descriptions = new()
        {
            { "atk1_entry", "치명 확률 +2%" },
            { "atk2_entry", "평타 치명 시 궁극기 쿨 -0.1초 (초당 최대 -0.5초)" },
            { "atk3_entry", "공격 속도 +3%" },
            { "pas1_entry", "충전탄 치명 확률 +20%" },
            { "pas2_entry", "충전탄 관통 +1" },
            { "pas3_entry", "처치 시 게이지 +0.3발" },
            { "dash1_entry", "대시 후 2초간 치명 확률 +5%" },
            { "dash2_entry", "대시 시 궁극기 쿨 -0.3초" },
            { "dash3_entry", "원소 피해 +2%" },
            { "skill1_entry", "충격파 피해 +3%" },
            { "skill2_entry", "충격파 치명 시 쿨 -0.3초" },
            { "skill3_entry", "표식 대상이 받는 피해 +3%" },
            { "ult1_entry", "파편 +1" },
            { "ult2_entry", "초기화 필요 치명 -1" },
            { "ult3_entry", "연쇄 단계당 피해 +5%" },
            { "atk_key", "평타 치명 시 3초간 치명 확률 +2% (최대 5중첩)" },
            { "dash_key", "원소 1개 선택. 평타, 대시, 스킬, 궁극기에 적용, 치명 시 발동" },
            { "skill_key", "충격파 치명 시 주변 적에게 전이" },
            { "pas_key", "충전탄 치명 시 게이지 절반 충전" },
            { "ult_key", "연쇄 상한 2회. 회차마다 필요 치명 +2, 궁극기 피해 -15%" },
        };

        [MenuItem("HJH/피드백 반영/전체 적용 (11-30)")]
        public static void ApplyAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Feedback] 플레이 중에는 적용하지 않습니다.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError("[Feedback] 저장 안 한 씬이 있어 중단: " + SceneManager.GetSceneAt(i).path);
                    return;
                }
            }

            ApplyTutorialAssets();
            ApplyRig();
            ApplyPickScene();
            ReplaceTexts(Ui + "SkillTreeScreen.prefab", ("찍은 것 전부 되돌리기", "전체 초기화"));
            ReplaceTexts(Ui + "ComboBindPanel.prefab", ("바인딩", "만들기"));
            ReplaceTexts(Ui + "ComboBindStation.prefab", ("콤보 바인딩", "콤보 만들기"));
            ApplyStationPrompt();
            ApplyTree();
            AssetDatabase.SaveAssets();
            Debug.Log("[Feedback] 적용 완료");
        }

        [MenuItem("HJH/피드백 반영/아웃 업그레이드 안내 다시 보기 (테스트)")]
        public static void RequestHint()
        {
            UpgradeHint.Clear();
            UpgradeHint.Request();
        }

        private static void ApplyTutorialAssets()
        {
            var dummy = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(DummyGuid));
            if (dummy == null)
            {
                Debug.LogError("[Feedback] 훈련 더미 프리팹이 없습니다.");
                return;
            }
            if (AssetDatabase.IsValidFolder(Steps))
                foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { Steps }))
                    AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            TutorialAssetSync.Sync(dummy);
        }

        private static void ApplyRig()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                BakeView(root.GetComponentInChildren<TutorialView>(true));

                LayoutComboList(root);

                PrefabUtility.SaveAsPrefabAsset(root, Rig);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("HJH/피드백 반영/콤보 표시 정리 (예전 칸 + 리스트)")]
        public static void ApplyComboDisplay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Feedback] 플레이 중에는 적용하지 않습니다.");
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(Rig);
            try
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child != null && child.name == "ComboGuideHud")
                        Object.DestroyImmediate(child.gameObject);
                LayoutComboList(root);
                RemoveComboBracket(root);
                PrefabUtility.SaveAsPrefabAsset(root, Rig);
                Debug.Log("[Feedback] 콤보 표시 정리 완료");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RemoveComboBracket(GameObject root)
        {
            foreach (ElementStackView view in root.GetComponentsInChildren<ElementStackView>(true))
            {
                var serialized = new SerializedObject(view);
                SerializedProperty bracket = serialized.FindProperty("bracket");
                SerializedProperty label = serialized.FindProperty("bracketLabel");
                foreach (Object part in new[] { bracket.objectReferenceValue, label.objectReferenceValue })
                {
                    if (part is not Component component)
                        continue;
                    component.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
                }
                bracket.objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void LayoutComboList(GameObject root)
        {
            var view = root.GetComponentInChildren<ElementStackView>(true);
            var row = view != null ? new SerializedObject(view).FindProperty("listRowTemplate").objectReferenceValue as RectTransform : null;
            var effect = row != null ? row.Find("Name") as RectTransform : null;
            Transform list = row;
            while (list != null && list.name != "ComboList")
                list = list.parent;
            if (effect == null || list == null)
            {
                Debug.LogError("[Feedback] 콤보 리스트 줄을 못 찾았습니다.");
                return;
            }

            var window = (RectTransform)list;
            window.sizeDelta = new Vector2(460f, window.sizeDelta.y);
            row.sizeDelta = new Vector2(row.sizeDelta.x, 56f);
            effect.anchorMin = Vector2.zero;
            effect.anchorMax = Vector2.one;
            effect.offsetMin = new Vector2(168f, 0f);
            effect.offsetMax = new Vector2(-10f, 0f);

            var text = effect.GetComponent<TMP_Text>();
            text.enableAutoSizing = false;
            text.fontSize = 17f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            EditorUtility.SetDirty(text);
        }

        private static void BakeView(TutorialView view)
        {
            if (view == null)
            {
                Debug.LogError("[Feedback] TutorialView 가 없습니다.");
                return;
            }
            view.gameObject.SetActive(true);
            view.BakeLayout();
            EditorUtility.SetDirty(view);
        }

        private static void ApplyPickScene()
        {
            string back = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(PickScene, OpenSceneMode.Single);
            BakeView(Object.FindFirstObjectByType<TutorialView>(FindObjectsInactive.Include));
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.text.StartsWith("우클릭 스킬과 궁극기"))
                    SetText(text, "우클릭 + 궁극기");
                else if (text.text.StartsWith("튜토리얼과 초반에는"))
                    SetText(text, string.Empty);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!string.IsNullOrEmpty(back) && back != PickScene)
                EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        private static void SetText(TMP_Text text, string value)
        {
            text.text = value;
            EditorUtility.SetDirty(text);
            PrefabUtility.RecordPrefabInstancePropertyModifications(text);
        }

        private static void ReplaceTexts(string path, (string from, string to) swap)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!text.text.Contains(swap.from))
                        continue;
                    text.text = text.text.Replace(swap.from, swap.to);
                    changed = true;
                }
                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyStationPrompt()
        {
            string path = Ui + "ComboBindStation.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var station = root.GetComponentInChildren<ComboBindStation>(true);
                if (station == null)
                    return;
                var serialized = new SerializedObject(station);
                serialized.FindProperty("usedPromptText").stringValue = "콤보 만들기 완료";
                if (serialized.ApplyModifiedPropertiesWithoutUndo())
                    PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyTree()
        {
            var tree = AssetDatabase.LoadMainAssetAtPath(Tree);
            if (tree == null)
            {
                Debug.LogError("[Feedback] 스킬 트리 에셋이 없습니다.");
                return;
            }
            var serialized = new SerializedObject(tree);
            SerializedProperty nodes = serialized.FindProperty("nodes");
            for (int i = 0; i < nodes.arraySize; i++)
            {
                SerializedProperty node = nodes.GetArrayElementAtIndex(i);
                if (Descriptions.TryGetValue(node.FindPropertyRelative("id").stringValue, out string description))
                    node.FindPropertyRelative("description").stringValue = description;
                foreach (string field in new[] { "tab", "displayName", "description" })
                {
                    SerializedProperty value = node.FindPropertyRelative(field);
                    value.stringValue = value.stringValue.Replace("대쉬", "대시");
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tree);
        }

        private static void SetArray(Object target, string property, List<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty list = serialized.FindProperty(property);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
