using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class SeatedPose : MonoBehaviour
    {
        [SerializeField, Tooltip("허벅지가 앞으로 뻗는 각도 (0 = 수평, +는 아래로)")] private float thighDown = 4f;
        [SerializeField, Tooltip("다리를 옆으로 벌리는 정도")] private float spread = 0.12f;
        [SerializeField, Tooltip("정강이가 앞으로 나가는 정도")] private float shinForward = 0.05f;
        [SerializeField, Range(0f, 1f), Tooltip("등을 세우는 정도 (휴머노이드가 아닐 때)")] private float upright = 0.85f;

        [Header("휴머노이드 상체 (근육 값 -1~1)")]
        [SerializeField, Tooltip("켜면 휴머노이드 상체를 아래 근육 값으로 덮어씀 (값 조정 전엔 끔)")] private bool humanUpper;
        [SerializeField] private float spineBend = 0.08f;
        [SerializeField] private float headNod = 0.15f;
        [SerializeField] private float armDown = -0.55f;
        [SerializeField] private float armForward = 0.45f;
        [SerializeField] private float elbow = 0.1f;
        [SerializeField] private float wrist = 0f;

        private Transform _facing;
        private Transform _spine, _head;
        private Transform _thighL, _kneeL, _footL, _thighR, _kneeR, _footR;
        private HumanPoseHandler _handler;
        private Transform _handlerRoot;
        private Vector3 _bodyForward;
        private HumanPose _pose;
        private int[] _spineIds, _nodIds, _armDownIds, _armFwdIds, _elbowIds, _wristIds, _zeroIds;

        public Transform Hips { get; private set; }

        public void Bind(Animator animator, Transform facing)
        {
            _facing = facing;
            if (animator != null && animator.avatar != null && animator.avatar.isHuman)
            {
                Hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                _thighL = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                _kneeL = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                _footL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                _thighR = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                _kneeR = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                _footR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                _handler = new HumanPoseHandler(animator.avatar, animator.transform);
                _handlerRoot = animator.transform;
                _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                _head = animator.GetBoneTransform(HumanBodyBones.Neck);
                _spineIds = Ids("Spine Front-Back", "Chest Front-Back", "UpperChest Front-Back");
                _nodIds = Ids("Neck Nod Down-Up", "Head Nod Down-Up");
                _armDownIds = Ids("Left Arm Down-Up", "Right Arm Down-Up");
                _armFwdIds = Ids("Left Arm Front-Back", "Right Arm Front-Back");
                _elbowIds = Ids("Left Forearm Stretch", "Right Forearm Stretch");
                _wristIds = Ids("Left Hand Down-Up", "Right Hand Down-Up");
                _zeroIds = Ids("Spine Left-Right", "Spine Twist Left-Right", "Chest Left-Right", "Chest Twist Left-Right",
                    "UpperChest Left-Right", "UpperChest Twist Left-Right", "Neck Tilt Left-Right", "Neck Turn Left-Right",
                    "Head Tilt Left-Right", "Head Turn Left-Right", "Left Shoulder Down-Up", "Right Shoulder Down-Up",
                    "Left Shoulder Front-Back", "Right Shoulder Front-Back", "Left Arm Twist In-Out", "Right Arm Twist In-Out",
                    "Left Forearm Twist In-Out", "Right Forearm Twist In-Out", "Left Hand In-Out", "Right Hand In-Out");
                return;
            }

            Hips = Find(transform, "Hips");
            _thighL = Find(transform, "LeftUpLeg");
            _kneeL = Find(transform, "LeftLeg");
            _footL = Find(transform, "LeftFoot");
            _thighR = Find(transform, "RightUpLeg");
            _kneeR = Find(transform, "RightLeg");
            _footR = Find(transform, "RightFoot");
            _spine = Find(transform, "Spine");
            _head = Find(transform, "Neck");
        }

        private static int[] Ids(params string[] names)
        {
            var ids = new int[names.Length];
            string[] all = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
                ids[i] = System.Array.IndexOf(all, names[i]);
            return ids;
        }

        private static Transform Find(Transform root, string token)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                int colon = n.LastIndexOf(':');
                if (colon >= 0)
                    n = n.Substring(colon + 1);
                if (n == token)
                    return t;
            }
            return null;
        }

        private void LateUpdate() => Apply();

        public void Apply()
        {
            if (_facing == null)
                return;

            if (_handler != null && humanUpper)
                Upper();
            else if (_spine != null && _head != null)
            {
                Vector3 up = (Vector3.up - _facing.forward * 0.06f).normalized;
                Quaternion fix = Quaternion.FromToRotation(_head.position - _spine.position, up);
                _spine.rotation = Quaternion.Slerp(Quaternion.identity, fix, upright) * _spine.rotation;
            }

            Leg(_thighL, _kneeL, _footL, -1f);
            Leg(_thighR, _kneeR, _footR, 1f);
        }

        private void Upper()
        {
            _handler.GetHumanPose(ref _pose);
            float yaw = _pose.bodyRotation.eulerAngles.y;
            _pose.bodyRotation = Quaternion.Euler(0f, yaw, 0f);
            _bodyForward = _handlerRoot.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            Set(_zeroIds, 0f);
            Set(_spineIds, spineBend);
            Set(_nodIds, headNod);
            Set(_armDownIds, armDown);
            Set(_armFwdIds, armForward);
            Set(_elbowIds, elbow);
            Set(_wristIds, wrist);
            _handler.SetHumanPose(ref _pose);
        }

        private void Set(int[] ids, float value)
        {
            foreach (int i in ids)
            {
                if (i >= 0)
                    _pose.muscles[i] = value;
            }
        }

        private void Leg(Transform thigh, Transform knee, Transform foot, float side)
        {
            if (thigh == null || knee == null || foot == null)
                return;

            Vector3 forward = _handler != null && humanUpper ? Vector3.ProjectOnPlane(_bodyForward, Vector3.up).normalized : _facing.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 thighDir = (forward * Mathf.Cos(thighDown * Mathf.Deg2Rad) + Vector3.down * Mathf.Sin(thighDown * Mathf.Deg2Rad) + right * side * spread).normalized;
            thigh.rotation = Quaternion.FromToRotation(knee.position - thigh.position, thighDir) * thigh.rotation;

            Vector3 shinDir = (Vector3.down + forward * shinForward + right * side * spread * 0.4f).normalized;
            knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, shinDir) * knee.rotation;
        }

        private void OnDestroy() => _handler?.Dispose();
    }
}
