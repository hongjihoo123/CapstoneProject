using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class GunnerMuzzleSetup
    {
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Character/GunnerV2/GunnerV2.prefab";
        private const string ControllerPath = "Assets/Members/HJH/05.Data/Character/GunnerV2/GunnerV2.controller";
        private const string SocketName = "GunMuzzle";

        [MenuItem("HJH/캐릭터/거너 총구 소켓 만들기")]
        public static void Build()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimationClip aim = null;
            foreach (AnimationClip clip in controller.animationClips)
                if (aim == null && clip.name.Contains("AimIdle"))
                    aim = clip;

            Vector3 localPosition;
            Quaternion localRotation;
            string handName;
            GameObject probe = Object.Instantiate(prefab);
            try
            {
                probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                aim.SampleAnimation(probe.GetComponentInChildren<Animator>().gameObject, 0f);

                Transform right = Find(probe.transform, "RightHand");
                Transform left = Find(probe.transform, "LeftHand");
                Vector3 barrel = left.position - right.position;
                barrel.y = 0f;
                barrel.Normalize();

                Vector3 tip = Tip(probe, barrel);
                handName = right.name;
                localPosition = right.InverseTransformPoint(tip);
                localRotation = Quaternion.Inverse(right.rotation) * Quaternion.LookRotation(barrel, Vector3.up);
                Debug.Log($"[GunnerMuzzle] 모델 기준 총구 {tip.ToString("F3")}, 총신 {barrel.ToString("F3")}");
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform hand = Find(contents.transform, "RightHand");
                Transform socket = hand.Find(SocketName);
                if (socket == null)
                {
                    socket = new GameObject(SocketName).transform;
                    socket.SetParent(hand, false);
                }
                socket.SetLocalPositionAndRotation(localPosition, localRotation);

                if (!socket.TryGetComponent(out MuzzleSocket muzzle))
                    muzzle = socket.gameObject.AddComponent<MuzzleSocket>();
                var serialized = new SerializedObject(muzzle);
                serialized.FindProperty("id").stringValue = GunMuzzleTracker.SocketId;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                Debug.Log($"[GunnerMuzzle] {handName}/{SocketName} 저장");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static Vector3 Tip(GameObject root, Vector3 barrel)
        {
            var points = new List<Vector3>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterial == null || !renderer.sharedMaterial.name.Contains("Rifle"))
                    continue;

                if (renderer is SkinnedMeshRenderer skinned)
                {
                    var baked = new Mesh();
                    skinned.BakeMesh(baked, true);
                    Matrix4x4 matrix = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
                    foreach (Vector3 v in baked.vertices)
                        points.Add(matrix.MultiplyPoint3x4(v));
                    Object.DestroyImmediate(baked);
                }
                else if (renderer.TryGetComponent(out MeshFilter filter))
                {
                    foreach (Vector3 v in filter.sharedMesh.vertices)
                        points.Add(filter.transform.TransformPoint(v));
                }
            }

            if (points.Count == 0)
                throw new System.InvalidOperationException("Rifle 머티리얼을 쓰는 메시를 못 찾음");

            float far = float.MinValue;
            float near = float.MaxValue;
            foreach (Vector3 p in points)
            {
                float along = Vector3.Dot(p, barrel);
                far = Mathf.Max(far, along);
                near = Mathf.Min(near, along);
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (Vector3 p in points)
            {
                if (Vector3.Dot(p, barrel) < far - (far - near) * 0.02f)
                    continue;
                sum += p;
                count++;
            }
            return sum / count;
        }

        private static Transform Find(Transform root, string boneName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == boneName || t.name.EndsWith(":" + boneName, System.StringComparison.Ordinal))
                    return t;
            return null;
        }
    }
}
