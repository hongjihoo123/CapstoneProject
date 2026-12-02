using System.Collections.Generic;
using System.Linq;
using Members.KYR._01.Scripts.temporary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class UpgradeMapBuilder
    {
        private const string SourcePath = "Assets/Members/HJH/01.Scene/Map_Shop.unity";
        private const string ScenePath = "Assets/Members/HJH/01.Scene/Map_Upgrade.unity";
        private const string TerrainSource = "Assets/Members/HJH/05.Data/Map/Map_Shop_TerrainData.asset";
        private const string TerrainCopy = "Assets/Members/HJH/05.Data/Map/Map_Upgrade_TerrainData.asset";
        private const string ShrinePath = "Assets/Members/KYR/02.Prefabs/SkillUpgrade/SkillUpgradeShrine.prefab";

        [MenuItem("HJH/맵/새 맵/강화 맵 만들기 (Map_Upgrade, 상점 맵 복사)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[UpgradeMap] 플레이를 끄고 실행하세요.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("[UpgradeMap] Map_Upgrade 가 이미 있습니다. 손본 내용을 지키려고 다시 만들지 않고 빌드 목록만 확인합니다.");
                AddToBuild();
                return;
            }

            var shrinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShrinePath);
            if (shrinePrefab == null || !AssetDatabase.CopyAsset(SourcePath, ScenePath))
            {
                Debug.LogError("[UpgradeMap] 상점 맵 복사 또는 강화 제단 프리팹 로드 실패");
                return;
            }
            bool terrainCopied = AssetDatabase.CopyAsset(TerrainSource, TerrainCopy);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (terrainCopied)
                    SwapTerrain(scene, AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainCopy));

                List<Vector3> spots = RemoveAltars(scene);
                Vector3 center = spots.Count > 0 ? spots.Aggregate(Vector3.zero, (a, b) => a + b) / spots.Count : Vector3.zero;
                var shrine = (GameObject)PrefabUtility.InstantiatePrefab(shrinePrefab, scene);
                shrine.transform.position = center;
                if (spots.Count > 0)
                {
                    Vector3 away = spots[0] - center;
                    away.y = 0f;
                    if (away.sqrMagnitude > 0.01f)
                        shrine.transform.rotation = Quaternion.LookRotation(-away.normalized, Vector3.up);
                }

                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[UpgradeMap] 상점 제단 {spots.Count}개 제거, 강화 제단을 {center} 에 놓았습니다.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            AddToBuild();
        }

        private static void SwapTerrain(Scene scene, TerrainData copy)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Terrain terrain in root.GetComponentsInChildren<Terrain>(true))
                {
                    terrain.terrainData = copy;
                    if (terrain.TryGetComponent(out TerrainCollider collider))
                        collider.terrainData = copy;
                }
            }
        }

        private static List<Vector3> RemoveAltars(Scene scene)
        {
            var spots = new List<Vector3>();
            var roots = new HashSet<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Altar altar in root.GetComponentsInChildren<Altar>(true))
                {
                    GameObject top = PrefabUtility.GetOutermostPrefabInstanceRoot(altar.gameObject) ?? altar.gameObject;
                    if (roots.Add(top))
                        spots.Add(top.transform.position);
                }
            }
            foreach (GameObject go in roots)
                Object.DestroyImmediate(go);
            return spots;
        }

        private static void AddToBuild()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Any(s => s.path == ScenePath))
            {
                int shop = list.FindIndex(s => s.path == SourcePath);
                list.Insert(shop >= 0 ? shop + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            AssetDatabase.SaveAssets();
        }
    }
}
