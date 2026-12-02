using System.IO;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.HJH._02.Scripts.Tutorial;
using HJH.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class TutorialStageApply
    {
        private const string ScenePath = "Assets/Members/HJH/01.Scene/Map_Training.unity";
        private const string DummyPath = "Assets/Members/HJH/05.Data/Training/TrainingDummy.prefab";
        private const string ElectricPath = "Assets/Members/KYR/02.Prefabs/Test/Pickup_Electric_ChainLightning.prefab";
        private const string EarthPath = "Assets/Members/KYR/02.Prefabs/Test/Pickup_Earth_Boulder.prefab";
        private const string StatuePrefix = "TutorialStatue_";

        [MenuItem("HJH/튜토리얼/새 순서 적용 (스킬 석상·콤보·피니시, 훈련장 배치)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Tutorial] 플레이 중에는 적용할 수 없습니다.");
                return;
            }

            var dummy = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPath);
            TutorialAssetSync.SyncStage(dummy);
            ApplyScene();
            Debug.Log("[Tutorial] 새 순서 적용 완료");
        }

        private static void ApplyScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Transform root = GameObject.Find("Map_Training")?.transform;
            if (root == null)
            {
                Debug.LogError("[Tutorial] Map_Training 루트를 못 찾았습니다.");
                return;
            }

            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name.StartsWith(StatuePrefix))
                    Object.DestroyImmediate(go);

            Place(ElectricPath, StatuePrefix + "Electric", root, new Vector3(-3.5f, 0f, -5.5f), scene);
            Place(EarthPath, StatuePrefix + "Earth", root, new Vector3(3.5f, 0f, -5.5f), scene);

            HealShrine shrine = Object.FindFirstObjectByType<HealShrine>();
            if (shrine != null)
            {
                Vector3 old = shrine.transform.position;
                float y = old.y;
                Vector3 to = root.TransformPoint(new Vector3(-11f, 0f, 6.5f));
                to.y = y;
                shrine.transform.position = to;
                Debug.Log($"[Tutorial] 회복 석상 {old} → {to}");
            }
            else Debug.LogWarning("[Tutorial] HealShrine 이 씬에 없습니다.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Place(string prefabPath, string objectName, Transform root, Vector3 local, UnityEngine.SceneManagement.Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Tutorial] 프리팹이 없습니다: " + prefabPath);
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.name = objectName;
            go.transform.position = root.TransformPoint(local);
        }
    }
}
