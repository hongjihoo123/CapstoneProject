using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    [DefaultExecutionOrder(200)]
    public class MarshmallowRoast : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Tooltip("마시멜로가 향할 곳 (불꽃 위)")] private Transform fireAim;
        [SerializeField, Tooltip("꼬치 루트. +Z 가 꼬치 방향")] private Transform stick;
        [SerializeField] private Transform stickMesh;
        [SerializeField] private Transform[] marshmallows;
        [SerializeField] private Renderer[] marshmallowRenderers;

        [Header("자세 (팔 길이 배수)")]
        [SerializeField] private float reach = 0.62f;
        [SerializeField] private float drop = 0.62f;
        [SerializeField, Tooltip("두 손 간격 (m)")] private float handGap = 0.11f;
        [SerializeField, Tooltip("뒤 손 뒤로 남는 꼬치 길이 (m)")] private float tail = 0.1f;
        [SerializeField] private Vector2 stickLength = new(0.7f, 1.25f);
        [SerializeField, Range(0f, 1f)] private float headLook = 0.45f;

        [Header("굽기")]
        [SerializeField] private Color raw = new(0.97f, 0.95f, 0.9f);
        [SerializeField] private Color toasted = new(0.78f, 0.52f, 0.25f);
        [SerializeField] private float toastSeconds = 30f;

        private CampArm _left, _right;
        private Transform _neck, _head;
        private float _t;
        private MaterialPropertyBlock _block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private void OnEnable()
        {
            _t = 0f;
            if (animator == null)
                return;
            Transform root = animator.transform;
            _left = new CampArm(root, "Left");
            _right = new CampArm(root, "Right");
            _neck = CampBones.Find(root, "Neck");
            _head = CampBones.Find(root, "Head");
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _left == null || !_left.Valid || !_right.Valid || fireAim == null || stick == null)
                return;
            _t += Time.deltaTime;
            float w = CampBones.Smooth(0f, 0.4f, _t);

            Vector3 up = Vector3.up, fwd = transform.forward, right = transform.right;
            Vector3 shoulders = (_left.Upper.position + _right.Upper.position) * 0.5f;
            float arm = (_left.Length + _right.Length) * 0.5f;
            Vector3 toFire = Vector3.ProjectOnPlane(fireAim.position - shoulders, up).normalized;

            Vector3 center = shoulders + fwd * (reach * arm) - up * (drop * arm) + right * (Vector3.Dot(toFire, right) * 0.25f * arm);
            center += up * (Mathf.Sin(_t * 1.1f) * 0.012f) + toFire * (Mathf.Sin(_t * 0.63f) * 0.015f);
            Vector3 dir = (fireAim.position - center).normalized;

            CampBones.Look(_neck, _head, fwd, fireAim.position, headLook * w);

            Vector3 rPole = _right.Upper.position + (right * 0.5f - up * 0.6f - fwd * 0.1f) * arm;
            Vector3 lPole = _left.Upper.position + (-right * 0.5f - up * 0.6f - fwd * 0.1f) * arm;
            _right.Reach(center - dir * (handGap * 0.5f), rPole, w);
            _left.Reach(center + dir * (handGap * 0.5f), lPole, w);
            _right.Curl(w * 0.9f);
            _left.Curl(w * 0.9f);

            Vector3 back = _right.Palm, front = _left.Palm;
            Vector3 axis = front - back;
            axis = axis.sqrMagnitude > 1e-4f ? Vector3.Slerp(axis.normalized, dir, 0.25f).normalized : dir;
            Vector3 root = back - axis * tail;
            float length = Mathf.Clamp(Vector3.Dot(fireAim.position - root, axis), stickLength.x, stickLength.y);
            stick.SetPositionAndRotation(root, Quaternion.LookRotation(axis, up) * Quaternion.Euler(0f, 0f, _t * 30f));
            Layout(length);
            Toast(Mathf.Clamp01(_t / toastSeconds));
        }

        private void Layout(float length)
        {
            if (stickMesh != null)
            {
                Vector3 s = stickMesh.localScale;
                stickMesh.localScale = new Vector3(s.x, length * 0.5f, s.z);
                stickMesh.localPosition = new Vector3(0f, 0f, length * 0.5f);
            }
            if (marshmallows == null)
                return;
            for (int i = 0; i < marshmallows.Length; i++)
            {
                if (marshmallows[i] != null)
                    marshmallows[i].localPosition = new Vector3(0f, 0f, length - 0.035f - i * 0.065f);
            }
        }

        private void Toast(float k)
        {
            if (marshmallowRenderers == null)
                return;
            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < marshmallowRenderers.Length; i++)
            {
                Renderer r = marshmallowRenderers[i];
                if (r == null)
                    continue;
                float near = i == 0 ? 1f : 0.55f;
                _block.SetColor(BaseColor, Color.Lerp(raw, toasted, k * near));
                r.SetPropertyBlock(_block);
            }
        }
    }
}
