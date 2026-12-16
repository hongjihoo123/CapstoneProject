using Assets.Members.HJH._02.Scripts.Char.Visual;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Assets.Members.HJH._02.Scripts.UI
{
    [ExecuteAlways]
    public class PickCamper : MonoBehaviour
    {
        [SerializeField, Tooltip("CharacterPickScreen 로스터 번호 (0부터)")] private int rosterIndex;
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController controller;
        [SerializeField, Tooltip("앉은 Idle 클립 (휴머노이드). 비우면 다리를 코드로 꺾음 (SeatedPose)")] private AnimationClip sitClip;
        [SerializeField, Tooltip("손에 든 소품(도끼 등)을 바닥 쪽으로 내림")] private bool restProps;
        [SerializeField, Tooltip("총 잡는 IK (건슬링어)")] private bool holdGun;
        [SerializeField, Tooltip("에디터에서 앉은 자세를 미리 보여줌")] private bool previewInEditor = true;

        private PlayableGraph _graph;

        public int RosterIndex => rosterIndex;

        public void Setup(int index, Animator target, RuntimeAnimatorController runtime, AnimationClip clip, bool rest, bool gun)
        {
            rosterIndex = index;
            animator = target;
            controller = runtime;
            sitClip = clip;
            restProps = rest;
            holdGun = gun;
        }

        private void OnEnable()
        {
            if (animator == null)
                return;
            if (Application.isPlaying)
                Begin();
            else if (previewInEditor)
                Preview();
        }

        private void OnDisable()
        {
            if (_graph.IsValid())
                _graph.Destroy();
        }

        private void OnValidate()
        {
            if (!Application.isPlaying && isActiveAndEnabled && previewInEditor && animator != null)
                Preview();
        }

        private bool UsesClip => sitClip != null && animator.isHuman;

        private void Begin()
        {
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (holdGun)
            {
                if (!animator.TryGetComponent(out GunHoldIK ik))
                    ik = animator.gameObject.AddComponent<GunHoldIK>();
                ik.BindStandalone(animator);
            }

            if (UsesClip)
                AnimationPlayableUtilities.PlayClip(animator, sitClip, out _graph);
            else
                Pose().enabled = true;

            if (restProps)
                Props().Bind(transform);
        }

        public void Preview()
        {
            if (UsesClip)
                sitClip.SampleAnimation(animator.gameObject, 0f);
            else
            {
                SeatedPose pose = Pose();
                pose.enabled = false;
                pose.Apply();
            }

            if (restProps)
            {
                PropRest props = Props();
                props.Bind(transform);
                props.Apply();
            }
        }

        private SeatedPose Pose()
        {
            if (!animator.TryGetComponent(out SeatedPose pose))
                pose = animator.gameObject.AddComponent<SeatedPose>();
            pose.Bind(animator, transform);
            return pose;
        }

        private PropRest Props()
        {
            if (!animator.TryGetComponent(out PropRest props))
                props = animator.gameObject.AddComponent<PropRest>();
            return props;
        }
    }
}
