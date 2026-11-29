using Assets.Members.HJH._02.Scripts.Char.Visual;
using Unity.Cinemachine;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.TopDown
{
    public class TopDownCameraImpact : CinemachineExtension, IPlayerCameraView
    {
        [SerializeField, Tooltip("줌 1 이 당기는 거리")] private float distance = 16f;
        [SerializeField, Tooltip("흔들림 1 당 기울어지는 각도")] private float shakeRollDegrees = 6f;
        [SerializeField, Tooltip("기울임 빠르기 (초당)")] private float rollFrequency = 22f;

        public Transform Target => ComponentOwner != null ? ComponentOwner.Follow : null;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Noise || !Application.isPlaying)
                return;

            Vector3 forward = state.RawOrientation * Vector3.forward;
            state.PositionCorrection += HitFeel.CurrentKick + forward * (distance * HitFeel.CurrentZoom);

            float amplitude = HitFeel.CurrentShake;
            if (amplitude <= 0f)
                return;

            float noise = (Mathf.PerlinNoise(Time.unscaledTime * rollFrequency, 7.3f) - 0.5f) * 2f;
            state.OrientationCorrection *= Quaternion.Euler(0f, 0f, noise * amplitude * shakeRollDegrees);
        }
    }
}
