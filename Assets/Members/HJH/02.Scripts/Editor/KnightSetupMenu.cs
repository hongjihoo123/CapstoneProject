using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class KnightSetupMenu
    {
        private const string Folder = "Assets/Members/HJH/05.Data/Character/Knight";
        private const string ModelPath = Folder + "/Model/Knight.fbx";
        private const string PrefabPath = Folder + "/Knight.prefab";
        private const string ControllerPath = Folder + "/Knight.controller";
        private const string DataPath = "Assets/Members/HJH/05.Data/Character/Char2_Chain.asset";
        private const string ToonPath = "Assets/Members/HJH/05.Data/Character/GunnerV2/GunnerV2_Toon.mat";
        private const string LogPath = "Captures/_knight_setup_log.txt";
        private const string PreviewPath = "Captures/knight_preview.png";
        private const float WorldHeight = 2.85f;

        private struct Clip
        {
            public string State, File;
            public int First, Last;
            public float Speed;
            public bool Loop, Mirror, ByAttackSpeed, FlatY;
        }

        private static readonly Clip[] Clips =
        {
            new() { State = "Idle", File = "Idle", Speed = 1f, Loop = true },
            new() { State = "Run", File = "Run", Speed = 1.15f, Loop = true },
            new() { State = "Dash", File = "Dash", Speed = 1.5f, Loop = true },
            new() { State = "Attack", File = "Attack1", First = 17, Last = 43, Speed = 1.6f, ByAttackSpeed = true },
            new() { State = "Attack2", File = "Attack2", First = 19, Last = 45, Speed = 1.6f, Mirror = true, ByAttackSpeed = true },
            new() { State = "Attack3", File = "Attack3", First = 6, Last = 44, Speed = 1.6f, ByAttackSpeed = true },
            new() { State = "Ultimate", File = "Ultimate_Leap", First = 24, Last = 52, Speed = 1.43f, FlatY = true },
            new() { State = "Spin", File = "SpinPose", First = 33, Last = 37, Speed = 0.3f, Loop = true },
            new() { State = "Hit", File = "Hit", First = 0, Last = 24, Speed = 1.5f },
            new() { State = "Dead", File = "Dead", Speed = 1f },
        };

        [InitializeOnLoadMethod]
        private static void AutoRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(ModelPath)
                    && (!File.Exists(PreviewPath) || AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) == null))
                    Build();
            };
        }

        [MenuItem("HJH/캐릭터/쌍도끼 기사 연결")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Knight] 플레이를 끄고 실행하세요.");
                return;
            }

            var log = new StringBuilder();
            try
            {
                AssetDatabase.Refresh();
                ImportModel(log);
                AnimatorController controller = BuildController(log);
                GameObject prefab = BuildPrefab(log);
                float scale = Assign(prefab, controller, log);
                RenderPreview(prefab, controller, scale);
                log.AppendLine("DONE");
            }
            catch (System.Exception e)
            {
                log.AppendLine("ERROR " + e);
                Debug.LogException(e);
            }

            Directory.CreateDirectory("Captures");
            File.WriteAllText(LogPath, log.ToString());
        }

        private static void ImportModel(StringBuilder log)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.SaveAndReimport();
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            log.AppendLine($"model avatar valid={avatar != null && avatar.isValid} human={avatar != null && avatar.isHuman}");
        }

        private static AnimationClip ImportClip(Clip clip)
        {
            string path = $"{Folder}/Anim/Knight_{clip.File}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            importer = (ModelImporter)AssetImporter.GetAtPath(path);
            ModelImporterClipAnimation settings = importer.defaultClipAnimations[0];
            float start = settings.firstFrame;
            settings.name = "Knight_" + clip.State;
            if (clip.Last > 0)
            {
                settings.firstFrame = start + clip.First;
                settings.lastFrame = Mathf.Min(settings.lastFrame, start + clip.Last);
            }
            settings.loopTime = clip.Loop;
            settings.mirror = clip.Mirror;
            settings.lockRootRotation = true;
            settings.keepOriginalOrientation = true;
            settings.lockRootHeightY = !clip.FlatY;
            settings.keepOriginalPositionY = true;
            settings.lockRootPositionXZ = false;
            importer.clipAnimations = new[] { settings };
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__"));
        }

        private static AnimatorController BuildController(StringBuilder log)
        {
            AnimationClip[] motions = Clips.Select(ImportClip).ToArray();
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(new AnimatorControllerParameter
                { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            for (int i = 0; i < Clips.Length; i++)
            {
                AnimatorState state = machine.AddState(Clips[i].State);
                state.motion = motions[i];
                state.speed = Clips[i].Speed;
                state.speedParameterActive = Clips[i].ByAttackSpeed;
                if (Clips[i].ByAttackSpeed)
                    state.speedParameter = "AttackSpeed";
                if (Clips[i].State == "Idle")
                    machine.defaultState = state;
                log.AppendLine($"state {Clips[i].State} length={motions[i].length:0.00} human={motions[i].isHumanMotion}");
            }

            machine.AddState("WeaponSkill").motion = motions.First(m => m.name == "Knight_Spin");
            AnimatorState cast = machine.AddState("Skill");
            cast.motion = motions.First(m => m.name == "Knight_Attack3");
            cast.speed = 1.8f;
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static Material ToonMaterial(string name)
        {
            string path = $"{Folder}/{name}_Toon.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(ToonPath));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Textures/{name}_BaseColor.jpg"));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject BuildPrefab(StringBuilder log)
        {
            Material body = ToonMaterial("Knight");
            Material axe = ToonMaterial("Axe");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material material = renderer.name.StartsWith("Axe") ? axe : body;
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                log.AppendLine($"renderer {renderer.name} parent={renderer.transform.parent.name}");
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        private static float Assign(GameObject prefab, RuntimeAnimatorController controller, StringBuilder log)
        {
            var instance = Object.Instantiate(prefab);
            SkinnedMeshRenderer skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            float height = skin.bounds.size.y;
            Object.DestroyImmediate(instance);
            float scale = WorldHeight / height;

            var data = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(DataPath));
            data.FindProperty("model").objectReferenceValue = prefab;
            data.FindProperty("animatorController").objectReferenceValue = controller;
            data.FindProperty("modelOffset").vector3Value = Vector3.zero;
            data.FindProperty("modelRotation").vector3Value = Vector3.zero;
            data.FindProperty("modelScale").floatValue = scale;
            data.FindProperty("description").stringValue =
                "도끼 두 자루를 쓰는 근접 브루저. 대시 타격으로 파고들고, 흡혈과 처치 공속으로 버티며 싸운다.";
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            log.AppendLine($"height={height:0.00} scale={scale:0.00}");
            return scale;
        }

        private static void RenderPreview(GameObject prefab, RuntimeAnimatorController controller, float scale)
        {
            string[] states = { "Idle", "Run", "Attack", "Attack2", "Attack3", "WeaponSkill", "Ultimate", "Dead" };
            const int size = 384;
            var sheet = new Texture2D(size * 4, size * 2, TextureFormat.RGBA32, false);
            var preview = new PreviewRenderUtility();
            try
            {
                preview.camera.fieldOfView = 30f;
                preview.camera.nearClipPlane = 0.1f;
                preview.camera.farClipPlane = 100f;
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.camera.backgroundColor = new Color(0.22f, 0.3f, 0.24f);
                preview.lights[0].intensity = 1.2f;
                preview.lights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                GameObject instance = Object.Instantiate(prefab);
                instance.transform.localScale = Vector3.one * scale;
                preview.AddSingleGO(instance);
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                Quaternion view = Quaternion.Euler(35f, 160f, 0f);
                preview.camera.transform.SetPositionAndRotation(new Vector3(0f, 1.3f, 0f) - view * Vector3.forward * 11f, view);

                for (int i = 0; i < states.Length; i++)
                {
                    animator.Rebind();
                    animator.Play(states[i], 0, states[i] == "Dead" ? 0.95f : 0.45f);
                    animator.Update(0f);

                    SkinnedMeshRenderer skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    var baked = new Mesh();
                    skin.BakeMesh(baked, true);
                    var still = new GameObject("Baked");
                    still.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                    still.transform.localScale = skin.transform.lossyScale;
                    still.AddComponent<MeshFilter>().sharedMesh = baked;
                    still.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                    preview.AddSingleGO(still);
                    skin.enabled = false;

                    preview.BeginStaticPreview(new Rect(0, 0, size, size));
                    preview.Render(true);
                    Texture2D shot = preview.EndStaticPreview();
                    Object.DestroyImmediate(still);
                    Object.DestroyImmediate(baked);
                    skin.enabled = true;
                    var cell = new RenderTexture(size, size, 0);
                    Graphics.Blit(shot, cell);
                    RenderTexture.active = cell;
                    sheet.ReadPixels(new Rect(0, 0, size, size), i % 4 * size, (1 - i / 4) * size);
                    RenderTexture.active = null;
                    cell.Release();
                    Object.DestroyImmediate(cell);
                }

                sheet.Apply();
                Directory.CreateDirectory("Captures");
                File.WriteAllBytes(PreviewPath, sheet.EncodeToPNG());
            }
            finally
            {
                preview.Cleanup();
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
