using System;
using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.Quest;
using Members.KYR._01.Scripts.SkillUpgrade;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HJH.EditorTools
{
    public static class UpgradeShrineLookBuilder
    {
        private const string SourcePrefab = "Assets/Members/KYR/02.Prefabs/SkillUpgrade/SkillUpgradeShrine.prefab";
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Prefab/UpgradeShrine.prefab";
        private const string ModelDir = "Assets/Members/HJH/05.Data/Models/UpgradeShrine/";
        private const string MatDir = "Assets/Members/HJH/05.Data/Materials/UpgradeShrine/";
        private const string ShaderDir = "Assets/Members/HJH/08.Effects/HealShrine/";
        private const string ShopScene = "Assets/Members/HJH/01.Scene/Map_Shop.unity";
        private const string UpgradeScene = "Assets/Members/HJH/01.Scene/Map_Upgrade.unity";
        private const float PromptHeight = 3.3f;

        [MenuItem("HJH/맵/업그레이드 석상 프리팹 만들기")]
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Directory.CreateDirectory(MatDir);
            ImportModel();
            Material statue = StatueMaterial();
            Material glow = GlowMaterial();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "UpgradeShrine.fbx");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
                AssetDatabase.CopyAsset(SourcePrefab, PrefabPath);

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (string part in new[] { "Model", "Top", "Look" })
                {
                    Transform old = root.transform.Find(part);
                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);
                }

                var look = new GameObject("Look").transform;
                look.SetParent(root.transform, false);
                Part(model, "Statue", look, statue, true).gameObject.AddComponent<Assets.Members.HJH.Environment.FadeOnlyBehind>();
                Part(model, "Glow", look, glow, false);

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(look, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.25f, 0.9f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.7f, 0.3f);
                light.range = 5f;
                light.intensity = 3f;
                light.shadows = LightShadows.None;

                foreach (CapsuleCollider old in root.GetComponents<CapsuleCollider>())
                    Object.DestroyImmediate(old);
                var block = root.AddComponent<CapsuleCollider>();
                block.center = new Vector3(0f, 1.5f, 0f);
                block.radius = 1.0f;
                block.height = 3.0f;

                var prompt = root.GetComponentInChildren<TextMeshPro>(true);
                Transform promptRoot = root.transform.Find("Prompt");
                if (promptRoot != null)
                    promptRoot.localPosition = new Vector3(0f, PromptHeight, 0f);
                else if (prompt != null)
                    prompt.transform.localPosition = new Vector3(0f, PromptHeight, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[UpgradeShrineLook] 프리팹 저장: " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("HJH/맵/업그레이드 석상 배치 + 바인딩 힐 석상 자리로 이동")]
        public static void ApplyToMaps()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[UpgradeShrineLook] 프리팹이 없음. 먼저 '업그레이드 석상 프리팹 만들기'");
                return;
            }

            string backup = "_RemovedBackup/" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + "_UpgradeShrineBind/";
            Directory.CreateDirectory(backup);

            Scene shop = OpenScene(ShopScene, out bool shopWasOpen);
            Scene upgrade = OpenScene(UpgradeScene, out bool upgradeWasOpen);
            if (!shop.IsValid() || !upgrade.IsValid())
                return;

            HealShrine heal = FindIn<HealShrine>(shop);
            if (heal == null)
            {
                Debug.LogError("[UpgradeShrineLook] Map_Shop 에서 HealShrine 을 못 찾음");
                return;
            }

            Vector3 spot = heal.transform.position;
            File.Copy(ShopScene, backup + Path.GetFileName(ShopScene), true);
            File.Copy(UpgradeScene, backup + Path.GetFileName(UpgradeScene), true);

            ComboBindStation shopBind = FindIn<ComboBindStation>(shop);
            Object.DestroyImmediate(heal.gameObject);
            Move(shopBind, spot);
            EditorSceneManager.MarkSceneDirty(shop);
            EditorSceneManager.SaveScene(shop);

            SkillUpgradeShrine old = FindIn<SkillUpgradeShrine>(upgrade);
            if (old != null)
            {
                Vector3 pos = old.transform.position;
                SceneManager.SetActiveScene(upgrade);
                var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, upgrade);
                made.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, HealShrineLookBuilder.FaceCameraYaw, 0f));
                Object.DestroyImmediate(old.gameObject);
            }
            Move(FindIn<ComboBindStation>(upgrade), spot);
            EditorSceneManager.MarkSceneDirty(upgrade);
            EditorSceneManager.SaveScene(upgrade);

            if (!shopWasOpen)
                EditorSceneManager.CloseScene(shop, true);
            if (!upgradeWasOpen)
                EditorSceneManager.CloseScene(upgrade, true);
            Debug.Log($"[UpgradeShrineLook] 바인딩 → {spot}, 백업 {backup}");
        }

        private static Scene OpenScene(string path, out bool wasOpen)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            wasOpen = scene.IsValid() && scene.isLoaded;
            if (wasOpen && scene.isDirty)
            {
                Debug.LogError($"[UpgradeShrineLook] {Path.GetFileName(path)} 에 저장 안 된 변경이 있어 중단");
                return default;
            }
            return wasOpen ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static T FindIn<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
        }

        private static void Move(ComboBindStation station, Vector3 spot)
        {
            if (station == null)
                return;
            station.transform.position = spot;
            PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);
        }

        private static void ImportModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelDir + "UpgradeShrine.fbx");
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.SaveAndReimport();
        }

        private static Renderer Part(GameObject model, string name, Transform parent, Material mat, bool shadows)
        {
            Transform source = model.transform.Find(name);
            if (source == null)
                throw new InvalidOperationException("모델에 '" + name + "' 가 없음");

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = source.localPosition;
            go.transform.localRotation = source.localRotation;
            go.transform.localScale = source.localScale;
            go.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        private static Material StatueMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "HealStatue.shader");
            Material m = LoadOrCreate("Upgrade_Statue", shader);
            m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "UpgradeShrine_BaseColor.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Saturation", 1.05f);
            m.SetFloat("_Brightness", 1.15f);
            m.SetFloat("_Simplify", 0f);
            m.SetColor("_ShadowColor", new Color(0.66f, 0.72f, 0.76f, 1f));
            m.SetFloat("_ShadowSoftness", 0.2f);
            m.SetFloat("_ReceiveShadow", 0.6f);
            m.SetFloat("_RimStrength", 0.25f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GlowMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "HealGlow.shader");
            Material m = LoadOrCreate("Upgrade_Glow", shader);
            m.SetColor("_Dark", new Color(0.82f, 0.36f, 0.07f, 1f));
            m.SetColor("_Mid", new Color(1f, 0.69f, 0.2f, 1f));
            m.SetColor("_Core", new Color(1f, 0.93f, 0.69f, 1f));
            m.SetColor("_EmissionColor", new Color(1.25f, 1.25f, 1.25f, 1f));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
                return m;
            m = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
