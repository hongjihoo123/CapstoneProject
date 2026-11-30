using System;
using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Quest;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HJH.EditorTools
{
    public static class HealShrineLookBuilder
    {
        public const float FaceCameraYaw = 215f;
        public const float PromptHeight = 3.75f;

        private const string PrefabPath = "Assets/Members/HJH/05.Data/Prefab/HealShrine.prefab";
        private const string ModelDir = "Assets/Members/HJH/05.Data/Models/HealShrine/";
        private const string MatDir = "Assets/Members/HJH/05.Data/Materials/HealShrine/";
        private const string ShaderDir = "Assets/Members/HJH/08.Effects/HealShrine/";
        private static readonly string[] OldParts = { "Model", "Top", "Icon", "Label", "Look" };
        private static readonly string[] Scenes =
        {
            "Assets/Members/HJH/01.Scene/_HJH_Map.unity",
            "Assets/Members/HJH/01.Scene/Map_Bridge_Normal.unity",
            "Assets/Members/HJH/01.Scene/Map_L_Normal.unity",
            "Assets/Members/HJH/01.Scene/Map_Shop.unity",
            "Assets/Members/HJH/01.Scene/Map_Training.unity",
        };

        [MenuItem("HJH/맵/회복 재단 석상 외형 적용")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Directory.CreateDirectory(MatDir);
            ImportModel();
            Material statue = StatueMaterial();
            Material glow = LoadOrCreate("Heal_Glow", AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "HealGlow.shader"));
            Material fall = LoadOrCreate("Heal_Fall", AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "HealFall.shader"));
            var mote = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Heal_Mote.mat");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "HealShrine.fbx");

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                ParticleSystem motes = root.GetComponentInChildren<ParticleSystem>(true);
                if (motes != null)
                    motes.transform.SetParent(root.transform, false);

                foreach (string part in OldParts)
                {
                    Transform old = root.transform.Find(part);
                    if (old != null)
                        Object.DestroyImmediate(old.gameObject);
                }
                foreach (Collider c in root.GetComponents<Collider>())
                    Object.DestroyImmediate(c);

                var look = new GameObject("Look").transform;
                look.SetParent(root.transform, false);

                Part(model, "Statue", look, statue, true).gameObject.AddComponent<Assets.Members.HJH.Environment.FadeOnlyBehind>();
                Renderer crystal = Part(model, "Glow", look, glow, false);
                Part(model, "Water", look, fall, false);

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(look, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.05f, 1.15f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.55f, 1f, 0.35f);
                light.range = 5f;
                light.intensity = 3f;
                light.shadows = LightShadows.None;

                if (motes != null)
                {
                    motes.transform.SetParent(look, false);
                    motes.transform.localPosition = new Vector3(0f, 0.95f, 0.85f);
                    var main = motes.main;
                    main.startColor = new Color(0.72f, 1f, 0.45f, 1f);
                    var shape = motes.shape;
                    shape.radius = 0.6f;
                    var col = motes.colorOverLifetime;
                    var grad = new Gradient();
                    grad.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 1f, 0.75f), 0f), new GradientColorKey(new Color(0.55f, 1f, 0.3f), 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                    col.color = grad;
                }
                else
                    Debug.LogWarning("[HealShrineLook] 입자(Motes)를 못 찾음: " + (mote != null ? mote.name : "-"));

                var block = root.AddComponent<CapsuleCollider>();
                block.center = new Vector3(0f, 1.6f, 0f);
                block.radius = 1.25f;
                block.height = 3.2f;

                var shrine = root.GetComponent<HealShrine>();
                var so = new SerializedObject(shrine);
                so.FindProperty("water").objectReferenceValue = crystal;
                so.FindProperty("glow").objectReferenceValue = light;
                so.FindProperty("motes").objectReferenceValue = motes;
                so.FindProperty("waterOn").colorValue = new Color(1.3f, 1.3f, 1.3f, 1f);
                so.FindProperty("waterOff").colorValue = new Color(0.2f, 0.26f, 0.22f, 1f);
                so.ApplyModifiedPropertiesWithoutUndo();

                var prompt = root.GetComponentInChildren<TextMeshPro>(true);
                if (prompt != null)
                    prompt.transform.localPosition = new Vector3(0f, PromptHeight, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[HealShrineLook] 석상 외형 저장: " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("HJH/맵/회복 재단 석상 정면을 카메라로 돌리기")]
        public static void FaceCamera()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            string backup = "_RemovedBackup/" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + "_HealShrineYaw/";
            Directory.CreateDirectory(backup);
            Quaternion want = Quaternion.Euler(0f, FaceCameraYaw, 0f);

            foreach (string path in Scenes)
            {
                string name = Path.GetFileNameWithoutExtension(path);
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (wasOpen && scene.isDirty)
                {
                    Debug.LogError($"[HealShrineLook] {name} 에 저장 안 된 변경이 있어 건너뜀");
                    continue;
                }
                if (!wasOpen)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                HealShrine[] shrines = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HealShrine>(true))
                    .Where(s => Quaternion.Angle(s.transform.rotation, want) > 0.5f).ToArray();
                if (shrines.Length > 0)
                {
                    File.Copy(path, backup + Path.GetFileName(path), true);
                    foreach (HealShrine shrine in shrines)
                    {
                        shrine.transform.rotation = want;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(shrine.transform);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
                Debug.Log($"[HealShrineLook] {name}: {shrines.Length}개 회전");
            }
        }

        private static void ImportModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelDir + "HealShrine.fbx");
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
            Material m = LoadOrCreate("Heal_Statue", shader);
            m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "HealShrine_BaseColor.png"));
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
