using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HJH.EditorTools
{
    public static class HealShrineMenu
    {
        private const string SourcePrefab = "Assets/Members/KYR/02.Prefabs/SkillUpgrade/SkillUpgradeShrine.prefab";
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Prefab/HealShrine.prefab";
        private const string MaterialDir = "Assets/Members/HJH/05.Data/Materials/HealShrine/";
        private const string NoticePath = "Assets/Members/HJH/05.Data/Prefab/UI/ScreenNotice.prefab";
        private const string TrainingScene = "Assets/Members/HJH/01.Scene/Map_Training.unity";
        private static readonly Color Tint = new(0.35f, 1f, 0.5f, 1f);

        private static readonly string[] PortalScenes =
        {
            "Assets/Members/HJH/01.Scene/_HJH_Map.unity",
            "Assets/Members/HJH/01.Scene/Map_Bridge_Normal.unity",
            "Assets/Members/HJH/01.Scene/Map_L_Normal.unity",
            "Assets/Members/HJH/01.Scene/Map_Shop.unity",
        };

        [MenuItem("HJH/맵/회복 재단 프리팹 만들기")]
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Directory.CreateDirectory(MaterialDir);
            GameObject root = PrefabUtility.LoadPrefabContents(SourcePrefab);
            try
            {
                foreach (MonoBehaviour behaviour in root.GetComponents<MonoBehaviour>())
                    Object.DestroyImmediate(behaviour);
                foreach (Collider collider in root.GetComponents<Collider>())
                    Object.DestroyImmediate(collider);

                Transform oldPrompt = root.transform.Find("Prompt");
                if (oldPrompt != null)
                    Object.DestroyImmediate(oldPrompt.gameObject);

                var made = new Dictionary<Material, Material>();
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is MeshRenderer == false && renderer is SpriteRenderer == false)
                        continue;
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] == null)
                            continue;
                        if (!made.TryGetValue(materials[i], out Material copy))
                        {
                            copy = TintedCopy(materials[i]);
                            made[materials[i]] = copy;
                        }
                        materials[i] = copy;
                    }
                    renderer.sharedMaterials = materials;
                }

                root.name = "HealShrine";
                var shrine = root.AddComponent<HealShrine>();
                shrine.BakeLayout();
                var serialized = new SerializedObject(shrine);
                serialized.FindProperty("noticePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScreenNotice>(NoticePath);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[HealShrine] 프리팹 저장: " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material TintedCopy(Material source)
        {
            string path = MaterialDir + "Heal_" + source.name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var copy = new Material(source) { name = "Heal_" + source.name };
            foreach (string property in new[] { "_BaseColor", "_Color", "_TintColor", "_EmissionColor" })
            {
                if (!copy.HasProperty(property))
                    continue;
                Color c = copy.GetColor(property);
                float strength = property == "_EmissionColor" ? Mathf.Max(c.maxColorComponent, 0.6f) : 1f;
                copy.SetColor(property, new Color(Tint.r * strength, Tint.g * strength, Tint.b * strength, c.a));
            }
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        [MenuItem("HJH/맵/회복 재단 포탈 옆에 배치")]
        public static void PlaceAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                BuildPrefab();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                return;

            string backup = "_RemovedBackup/" + System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + "_HealShrine/";
            Directory.CreateDirectory(backup);

            foreach (string path in PortalScenes.Append(TrainingScene))
            {
                Scene already = SceneManager.GetSceneByPath(path);
                if (already.IsValid() && already.isLoaded && already.isDirty)
                {
                    Debug.LogError($"[HealShrine] {Path.GetFileNameWithoutExtension(path)} 가 열려 있고 저장 안 된 변경이 있어 건너뜀");
                    continue;
                }

                bool wasOpen = already.IsValid() && already.isLoaded;
                File.Copy(path, backup + Path.GetFileName(path), true);
                Scene scene = wasOpen ? already : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                foreach (HealShrine old in InScene<HealShrine>(scene))
                    Object.DestroyImmediate(old.gameObject);

                int placed = 0;
                MapPortalTrigger[] portals = InScene<MapPortalTrigger>(scene);
                foreach (MapPortalTrigger portal in portals)
                {
                    if (TryFindSpot(portal.transform, Reach(portal), out Vector3 spot))
                    {
                        Place(prefab, scene, spot, portal.transform.position);
                        placed++;
                    }
                }

                if (portals.Length == 0)
                {
                    Transform start = InScene<Members.KYR._01.Scripts.Player.PlayerAgent>(scene).Select(p => p.transform).FirstOrDefault();
                    if (start != null && TryFindSpot(start, 4f, out Vector3 spot))
                    {
                        Place(prefab, scene, spot, start.position);
                        placed++;
                    }
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
                Debug.Log($"[HealShrine] {Path.GetFileNameWithoutExtension(path)}: {placed}개 배치");
            }

            Debug.Log("[HealShrine] 배치 끝. 씬 백업: " + backup);
        }

        private static T[] InScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static float Reach(MapPortalTrigger portal)
        {
            float reach = 2f;
            foreach (Collider collider in portal.GetComponentsInChildren<Collider>(true))
                reach = Mathf.Max(reach, Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.z));
            return reach + 3.5f;
        }

        private static bool TryFindSpot(Transform anchor, float distance, out Vector3 spot)
        {
            Vector3 right = anchor.right;
            right.y = 0f;
            right = right.sqrMagnitude > 0.01f ? right.normalized : Vector3.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3[] directions = { right, -right, (right - forward).normalized, (-right - forward).normalized, -forward, forward };

            foreach (float scale in new[] { 1f, 1.3f, 0.8f })
            {
                foreach (Vector3 dir in directions)
                {
                    Vector3 want = anchor.position + dir * distance * scale;
                    if (!NavMesh.SamplePosition(want, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                        continue;
                    if (NavMesh.SamplePosition(anchor.position, out NavMeshHit from, 3f, NavMesh.AllAreas)
                        && NavMesh.Raycast(from.position, hit.position, out _, NavMesh.AllAreas))
                        continue;
                    spot = hit.position;
                    return true;
                }
            }

            spot = default;
            return false;
        }

        private static void Place(GameObject prefab, Scene scene, Vector3 spot, Vector3 lookFrom)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Vector3 face = lookFrom - spot;
            face.y = 0f;
            go.transform.SetPositionAndRotation(spot, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-face) : Quaternion.identity);
        }
    }
}
