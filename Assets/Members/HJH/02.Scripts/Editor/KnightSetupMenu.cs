using Assets.Members.HJH._02.Scripts.Char.Visual;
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
        private const float AxeScale = 1.6f;
        private const string MaskPath = Folder + "/Knight_Upper.mask";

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

        private static readonly (string Name, float X, float Y, float TimeScale)[] Strafes =
        {
            ("RunBack", 0f, -1f, 1f),
            ("WalkLeft", -1f, 0f, 1.7f),
            ("WalkRight", 1f, 0f, 1.7f),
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
                RenderPreview(prefab, controller, scale, log);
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

            AddMoveTree(controller, motions.First(m => m.name == "Knight_Run"), log);
            machine.AddState("WeaponSkill").motion = motions.First(m => m.name == "Knight_Spin");
            AnimatorState cast = machine.AddState("Skill");
            cast.motion = motions.First(m => m.name == "Knight_Attack3");
            cast.speed = 1.8f;
            AddUpperLayer(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddMoveTree(AnimatorController controller, AnimationClip forward, StringBuilder log)
        {
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
                { name = "MoveY", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var tree = new BlendTree
            {
                name = "Move", blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = "MoveX", blendParameterY = "MoveY", hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(forward, new Vector2(0f, 1f));
            foreach (var strafe in Strafes)
            {
                AnimationClip motion = ImportClip(new Clip { State = strafe.Name, File = strafe.Name, Loop = true });
                tree.AddChild(motion, new Vector2(strafe.X, strafe.Y));
                log.AppendLine($"move {strafe.Name} length={motion.length:0.00} human={motion.isHumanMotion}");
            }
            ChildMotion[] children = tree.children;
            for (int i = 0; i < Strafes.Length; i++)
                children[i + 1].timeScale = Strafes[i].TimeScale;
            tree.children = children;
            controller.layers[0].stateMachine.states.First(s => s.state.name == "Run").state.motion = tree;
        }

        private static void AddUpperLayer(AnimatorController controller)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, MaskPath);
            }
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part is AvatarMaskBodyPart.Body or AvatarMaskBodyPart.Head
                    or AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm
                    or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);

            controller.AddLayer("Upper");
            AnimatorControllerLayer[] layers = controller.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 1f;
            controller.layers = layers;

            AnimatorStateMachine upper = layers[1].stateMachine;
            foreach (ChildAnimatorState child in layers[0].stateMachine.states)
            {
                AnimatorState source = child.state;
                if (source.name is not ("Idle" or "Run" or "Attack" or "Attack2" or "Attack3" or "Hit"))
                    continue;
                AnimatorState state = upper.AddState(source.name);
                state.motion = source.motion;
                state.speed = source.speed;
                state.speedParameterActive = source.speedParameterActive;
                state.speedParameter = source.speedParameter;
                if (source.name == "Idle")
                    upper.defaultState = state;
            }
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
                if (renderer.name.StartsWith("Axe"))
                    renderer.transform.localScale *= AxeScale;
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

        private static void RenderPreview(GameObject prefab, RuntimeAnimatorController controller, float scale, StringBuilder log)
        {
            string[] states = { "Attack", "Run+Attack!", "Run+Attack", "Run@-1,0+Attack",
                "Attack2", "Run+Attack2!", "Run+Attack2", "Run@-1,0+Attack2",
                "Attack3", "Run+Attack3!", "Run+Attack3", "Run@-1,0+Attack3" };
            const int size = 384;
            var sheet = new Texture2D(size * 4, size * 3, TextureFormat.RGBA32, false);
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
                    string[] layered = states[i].TrimEnd('!').Split('+');
                    string[] move = layered[0].Split('@', ',');
                    if (move.Length > 1)
                    {
                        animator.SetFloat("MoveX", float.Parse(move[1]));
                        animator.SetFloat("MoveY", float.Parse(move[2]));
                    }
                    animator.Play(move[0], 0, 0.45f);
                    animator.SetLayerWeight(1, layered.Length > 1 ? 1f : 0f);
                    if (layered.Length > 1)
                        animator.Play(layered[1], 1, 0.45f);
                    animator.Update(0f);

                    var torso = new TorsoMatch();
                    if (layered.Length > 1 && !states[i].EndsWith("!"))
                    {
                        Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                        Quaternion before = spine.rotation;
                        torso.Apply(animator, 1);
                        log.AppendLine($"torso {states[i]} turned={Quaternion.Angle(before, spine.rotation):0}");
                    }
                    torso.Dispose();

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
                    sheet.ReadPixels(new Rect(0, 0, size, size), i % 4 * size, (2 - i / 4) * size);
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
