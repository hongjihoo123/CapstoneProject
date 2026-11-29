using Assets.Members.HJH._02.Scripts.Char.TopDown;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class CinemachineRigMenu
    {
        private const string RigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string CameraName = "CM Player Camera";

        [MenuItem("HJH/카메라/PlayerRig 를 시네머신으로 전환")]
        public static void Convert()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[CM] 플레이를 끄고 실행하세요.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(RigPath);
            try
            {
                var follow = root.GetComponentInChildren<TopDownCameraFollow>(true);
                if (follow == null)
                {
                    Debug.LogWarning("[CM] TopDownCameraFollow 가 없습니다. 이미 전환했을 수 있습니다.");
                    return;
                }

                var data = new SerializedObject(follow);
                var target = (Transform)data.FindProperty("target").objectReferenceValue;
                float distance = data.FindProperty("distance").floatValue;
                float pitch = data.FindProperty("pitch").floatValue;
                float yaw = data.FindProperty("yaw").floatValue;
                float smoothTime = data.FindProperty("smoothTime").floatValue;
                float roll = data.FindProperty("shakeRollDegrees").floatValue;
                float frequency = data.FindProperty("shakeFrequency").floatValue;
                if (target == null)
                {
                    Debug.LogError("[CM] 카메라 대상(target)이 비어 있어 중단합니다.");
                    return;
                }

                var main = follow.GetComponent<Camera>();
                Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 offset = Vector3.up - rotation * Vector3.forward * distance;

                var brain = main.GetComponent<CinemachineBrain>();
                if (brain == null)
                    brain = main.gameObject.AddComponent<CinemachineBrain>();
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;

                var go = new GameObject(CameraName);
                go.transform.SetParent(main.transform.parent, false);
                go.transform.SetPositionAndRotation(target.position + offset, rotation);
                main.transform.SetPositionAndRotation(go.transform.position, rotation);

                var vcam = go.AddComponent<CinemachineCamera>();
                vcam.Follow = target;
                vcam.Lens = LensSettings.FromCamera(main);

                var body = go.AddComponent<CinemachineFollow>();
                body.FollowOffset = offset;
                var tracker = body.TrackerSettings;
                tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
                tracker.PositionDamping = Vector3.one * (smoothTime * 3f);
                body.TrackerSettings = tracker;

                var listener = go.AddComponent<CinemachineImpulseListener>();
                listener.ChannelMask = 1;
                listener.Gain = 1f;
                listener.UseCameraSpace = true;

                var impact = new SerializedObject(go.AddComponent<TopDownCameraImpact>());
                impact.FindProperty("distance").floatValue = distance;
                impact.FindProperty("shakeRollDegrees").floatValue = roll;
                impact.FindProperty("rollFrequency").floatValue = frequency;
                impact.ApplyModifiedPropertiesWithoutUndo();

                Object.DestroyImmediate(follow);
                PrefabUtility.SaveAsPrefabAsset(root, RigPath);
                Debug.Log($"[CM] PlayerRig 전환 완료 — offset {offset}, damping {smoothTime * 3f}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
