using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class CastLayerSetup
    {
        private const string Folder = "Assets/Members/HJH/05.Data/Character/GunnerV2";
        private const string ControllerPath = Folder + "/GunnerV2.controller";
        private const string UpperMaskPath = Folder + "/GunnerV2_Upper.mask";
        private const string LeftMaskPath = Folder + "/GunnerV2_LeftArm.mask";
        private const string ModelPath = Folder + "/GunnerV2.prefab";
        private const string BackupPath = "Assets/Members/HJH/Backups/GunnerV2_before_castlayer_1129.controller.bak";
        private const string LayerName = "Cast";
        private const string LeftRoot = "mixamorig:LeftShoulder";
        private const string LogPath = "Captures/_castlayer_log.txt";

        [MenuItem("HJH/디버그/스킬 자세 시연 켜기 (다음 플레이)")]
        private static void DemoOn() => UnityEditor.SessionState.SetBool(Char.Character.CastPoseDemo.SessionKey, true);

        [MenuItem("HJH/디버그/스킬 자세 시연 끄기")]
        private static void DemoOff() => UnityEditor.SessionState.SetBool(Char.Character.CastPoseDemo.SessionKey, false);

        [MenuItem("HJH/디버그/적 죽음 확인 켜기 (다음 플레이)")]
        private static void DeathOn() => UnityEditor.SessionState.SetBool(Char.Character.EnemyDeathCheck.SessionKey, true);

        [MenuItem("HJH/디버그/적 죽음 확인 끄기")]
        private static void DeathOff() => UnityEditor.SessionState.SetBool(Char.Character.EnemyDeathCheck.SessionKey, false);

        [MenuItem("HJH/캐릭터/스킬 동작 왼팔 레이어 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[CastLayer] 플레이를 끄고 실행하세요.");
                return;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var upper = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperMaskPath);
            if (controller == null || upper == null)
            {
                Debug.LogError("[CastLayer] GunnerV2 컨트롤러 또는 Upper 마스크를 찾지 못했습니다.");
                return;
            }

            if (!File.Exists(BackupPath))
                File.Copy(ControllerPath, BackupPath);

            AvatarMask mask = BuildMask(upper);
            BuildLayer(controller, mask);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            WriteArmLog(controller);
            Debug.Log("[CastLayer] Cast 레이어 완료. " + LogPath);
        }

        private static AvatarMask BuildMask(AvatarMask upper)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(LeftMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, LeftMaskPath);
            }

            for (AvatarMaskBodyPart part = 0; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, false);

            mask.transformCount = upper.transformCount;
            for (int i = 0; i < upper.transformCount; i++)
            {
                string path = upper.GetTransformPath(i);
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, path.Contains(LeftRoot));
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static void BuildLayer(AnimatorController controller, AvatarMask mask)
        {
            AnimatorControllerLayer[] layers = controller.layers;
            int existing = System.Array.FindIndex(layers, l => l.name == LayerName);
            if (existing >= 0)
                controller.RemoveLayer(existing);

            var machine = new AnimatorStateMachine { name = LayerName, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(machine, controller);
            machine.AddState("Empty");

            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                AnimatorState source = child.state;
                if (!source.name.StartsWith("Cast_") && source.name != "Skill")
                    continue;
                AnimatorState state = machine.AddState(source.name);
                state.motion = source.motion;
                state.speed = source.speed;
                state.speedParameterActive = source.speedParameterActive;
                state.speedParameter = source.speedParameter;
                state.writeDefaultValues = source.writeDefaultValues;
            }

            controller.AddLayer(new AnimatorControllerLayer
            {
                name = LayerName,
                stateMachine = machine,
                avatarMask = mask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                defaultWeight = 0f
            });
        }

        private static void WriteArmLog(AnimatorController controller)
        {
            var log = new StringBuilder();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            AnimationClip aim = controller.animationClips.FirstOrDefault(c => c != null && c.name.Contains("AimIdle"));
            if (model == null || aim == null)
            {
                File.WriteAllText(LogPath, "모델 또는 AimIdle 클립 없음");
                return;
            }

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                Transform root = go.GetComponentInChildren<Animator>().transform;
                Transform hips = Find(root, "Hips"), left = Find(root, "LeftHand"), right = Find(root, "RightHand");
                aim.SampleAnimation(root.gameObject, 0f);
                Vector3 l0 = hips.InverseTransformPoint(left.position), r0 = hips.InverseTransformPoint(right.position);

                foreach (ChildAnimatorState child in controller.layers.First(l => l.name == LayerName).stateMachine.states)
                {
                    if (child.state.motion is not AnimationClip clip)
                        continue;
                    float maxL = 0f, maxR = 0f;
                    for (float t = 0f; t <= clip.length; t += 1f / 30f)
                    {
                        clip.SampleAnimation(root.gameObject, t);
                        maxL = Mathf.Max(maxL, Vector3.Distance(hips.InverseTransformPoint(left.position), l0));
                        maxR = Mathf.Max(maxR, Vector3.Distance(hips.InverseTransformPoint(right.position), r0));
                    }
                    log.AppendLine($"{child.state.name}: 왼손 최대 이동 {maxL:0.00}, 오른손 최대 이동 {maxR:0.00} (조준 자세 기준, 엉덩이 로컬)");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            File.WriteAllText(LogPath, log.ToString());
        }

        private static Transform Find(Transform root, string bone) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == bone || t.name.EndsWith(":" + bone));
    }
}
