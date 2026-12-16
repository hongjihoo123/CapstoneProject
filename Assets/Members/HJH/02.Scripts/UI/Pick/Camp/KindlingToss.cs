using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    [DefaultExecutionOrder(200)]
    public class KindlingToss : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Tooltip("장작이 떨어질 곳")] private Transform fireLand;
        [SerializeField, Tooltip("나뭇가지 더미 맨 위 (집는 곳)")] private Transform pickPoint;
        [SerializeField, Tooltip("던지는 나뭇가지 한 개")] private Transform thrown;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light flare;
        [SerializeField, Tooltip("던지는 손")] private bool rightHand = true;

        [Header("타이밍 (초)")]
        [SerializeField] private float firstDelay = 1.2f;
        [SerializeField] private Vector2 rest = new(2.5f, 4.5f);
        [SerializeField] private float flightTime = 0.55f;
        [SerializeField] private float burnTime = 3f;

        [Header("자세 (어깨 기준, 팔 길이 배수. x 는 더미 쪽이 +)")]
        [SerializeField] private Vector3 cock = new(0.15f, -0.6f, 0.45f);
        [SerializeField, Tooltip("불 쪽으로 뻗는 정도, 높이")] private Vector2 release = new(0.8f, -0.1f);
        [SerializeField] private Vector2 follow = new(0.85f, 0.12f);
        [SerializeField] private float reachLean = 14f;
        [SerializeField, Tooltip("던질 때 불 쪽으로 숙이는 각도")] private float bend;

        [Header("다른 손에 든 장작 다발 (비우면 안 듦)")]
        [SerializeField, Tooltip("+Z 가 장작 방향, 집는 곳은 pickPoint")] private Transform bundle;
        [SerializeField, Tooltip("다발 든 손 위치. 그 어깨 기준 (바깥, 위, 앞) 팔 길이 배수")] private Vector3 carry = new(0.3f, -0.85f, 0.25f);
        [SerializeField] private float twist = 16f;
        [SerializeField] private int sparkCount = 28;
        [SerializeField] private float flareIntensity = 1.6f;

        private const float Grab = 0.65f, Cocked = 1.15f, Released = 1.4f, Followed = 1.7f, Done = 2.4f;

        private CampArm _arm, _carry;
        private Transform _neck, _head, _chest, _spine;
        private float _clock, _cycle;
        private bool _held, _flying;
        private float _flightT, _burnT = -1f;
        private Vector3 _from, _velocity, _spinAxis;
        private Quaternion _landRot;
        private Vector3 _thrownScale;
        private MaterialPropertyBlock _block;
        private Renderer _thrownRenderer;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private void OnEnable()
        {
            _clock = -firstDelay;
            _cycle = Done + Random.Range(rest.x, rest.y);
            _held = _flying = false;
            _burnT = -1f;
            if (thrown != null)
            {
                _thrownScale = thrown.localScale;
                _thrownRenderer = thrown.GetComponentInChildren<Renderer>(true);
                thrown.gameObject.SetActive(false);
            }
            if (flare != null)
                flare.intensity = 0f;
            if (animator == null)
                return;
            Transform root = animator.transform;
            _arm = new CampArm(root, rightHand ? "Right" : "Left");
            _carry = new CampArm(root, rightHand ? "Left" : "Right");
            _neck = CampBones.Find(root, "Neck");
            _head = CampBones.Find(root, "Head");
            _chest = CampBones.Find(root, "Spine2");
            _spine = CampBones.Find(root, "Spine");
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _arm == null || !_arm.Valid || fireLand == null || pickPoint == null)
                return;
            float dt = Time.deltaTime;
            _clock += dt;
            if (_clock >= _cycle)
            {
                _clock -= _cycle;
                _cycle = Done + Random.Range(rest.x, rest.y);
            }

            Vector3 up = Vector3.up, fwd = transform.forward;
            Vector3 side = transform.right * Mathf.Sign(Vector3.Dot(pickPoint.position - transform.position, transform.right));
            float arm = _arm.Length;
            bool active = _clock >= 0f;
            float t = Mathf.Max(0f, _clock);

            float lean = active ? CampBones.Smooth(0f, Grab, t) * (1f - CampBones.Smooth(Grab, Cocked, t)) : 0f;
            float swing = active ? CampBones.Smooth(Grab, Released, t) * (1f - CampBones.Smooth(Followed, Done, t)) : 0f;
            if (_spine != null && lean > 0f)
                _spine.rotation = Quaternion.AngleAxis(reachLean * lean, Vector3.Cross(side, up)) * _spine.rotation;
            if (_chest != null && swing > 0f)
            {
                float turn = Mathf.Sign(Vector3.Dot(Vector3.Cross(fwd, fireLand.position - _chest.position), up));
                _chest.rotation = Quaternion.AngleAxis(turn * twist * swing, up) * _chest.rotation;
            }
            if (_spine != null && bend > 0f && swing > 0f)
            {
                Vector3 flat = Vector3.ProjectOnPlane(fireLand.position - _spine.position, up).normalized;
                _spine.rotation = Quaternion.AngleAxis(bend * swing, Vector3.Cross(up, flat)) * _spine.rotation;
            }
            Carry(up, fwd);

            bool watch = thrown != null && (_flying || _burnT >= 0f && _burnT < 1f);
            Vector3 look = watch ? thrown.position : lean > 0.3f ? pickPoint.position : fireLand.position;
            CampBones.Look(_neck, _head, fwd, look, 0.25f + 0.35f * Mathf.Max(lean, swing) + (_flying ? 0.2f : 0f));

            Vector3 shoulder = _arm.Upper.position;
            Vector3 cockPos = shoulder + (side * cock.x + up * cock.y + fwd * cock.z) * arm;
            Vector3 toFire = Vector3.ProjectOnPlane(fireLand.position - shoulder, up).normalized;
            Vector3 relPos = shoulder + (toFire * release.x + up * release.y) * arm;
            Vector3 folPos = shoulder + (toFire * follow.x + up * follow.y) * arm;
            Vector3 grabPos = pickPoint.position;

            float w = active ? CampBones.Smooth(0f, Grab * 0.8f, t) * (1f - CampBones.Smooth(Followed, Done, t)) : 0f;
            Vector3 target = t < Grab ? grabPos
                : t < Cocked ? Vector3.Lerp(grabPos, cockPos, CampBones.Smooth(Grab, Cocked, t))
                : t < Released ? Vector3.Lerp(cockPos, relPos, Mathf.Pow(Mathf.InverseLerp(Cocked, Released, t), 1.6f))
                : Vector3.Lerp(relPos, folPos, CampBones.Smooth(Released, Followed, t));
            Vector3 armSide = Outward(_arm);
            Vector3 pole = shoulder + (armSide * 0.5f - up * 0.6f - fwd * 0.25f) * arm;
            _arm.Reach(target, pole, w);
            _arm.Curl(w * (t > Grab * 0.85f && t < Released ? 0.9f : 0.35f));

            bool shouldHold = active && t >= Grab && t < Released;
            if (shouldHold && !_held && thrown != null)
                Pick();
            if (_held && !shouldHold)
                Throw();
            if (_held)
                thrown.SetPositionAndRotation(_arm.Palm, Quaternion.LookRotation(_arm.GripAxis, _arm.PalmNormal));

            Fly(dt);
            Burn(dt);
        }

        private Vector3 Outward(CampArm a)
        {
            Vector3 center = _chest != null ? _chest.position : transform.position;
            return transform.right * Mathf.Sign(Vector3.Dot(a.Upper.position - center, transform.right));
        }

        private void Carry(Vector3 up, Vector3 fwd)
        {
            if (bundle == null || _carry == null || !_carry.Valid)
                return;
            float arm = _carry.Length;
            Vector3 outSide = Outward(_carry);
            Vector3 hold = _carry.Upper.position + (outSide * carry.x + up * carry.y + fwd * carry.z) * arm;
            float settle = CampBones.Smooth(0f, 0.4f, Time.timeSinceLevelLoad);
            _carry.Reach(hold, _carry.Upper.position + (outSide * 0.6f - up * 0.4f - fwd * 0.3f) * arm, settle);
            _carry.Curl(settle * 0.9f);
            Camera cam = Camera.main;
            Vector3 along = Vector3.ProjectOnPlane(cam != null ? cam.transform.right : fwd, up).normalized;
            bundle.SetPositionAndRotation(_carry.Palm, Quaternion.LookRotation(along, up));
        }

        private void Pick()
        {
            _held = true;
            _flying = false;
            _burnT = -1f;
            thrown.localScale = _thrownScale;
            Tint(0f);
            thrown.gameObject.SetActive(true);
        }

        private void Throw()
        {
            _held = false;
            _flying = true;
            _flightT = 0f;
            _from = thrown.position;
            Vector3 land = fireLand.position + Random.insideUnitSphere * 0.06f;
            land.y = fireLand.position.y;
            _velocity = (land - _from) / flightTime - 0.5f * Physics.gravity * flightTime;
            _spinAxis = Random.onUnitSphere;
            _landRot = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), 90f + Random.Range(-15f, 15f));
        }

        private void Fly(float dt)
        {
            if (!_flying)
                return;
            _flightT += dt;
            float t = Mathf.Min(_flightT, flightTime);
            thrown.position = _from + _velocity * t + 0.5f * Physics.gravity * (t * t);
            thrown.rotation = Quaternion.AngleAxis(620f * dt, _spinAxis) * thrown.rotation;
            if (_flightT < flightTime)
                return;
            _flying = false;
            _burnT = 0f;
            thrown.rotation = _landRot;
            if (sparks != null)
            {
                sparks.transform.position = thrown.position;
                sparks.Emit(sparkCount);
            }
        }

        private void Burn(float dt)
        {
            if (flare != null)
            {
                float k = _burnT < 0f ? 0f : Mathf.Clamp01(_burnT / 0.12f) * (1f - Mathf.Clamp01((_burnT - 0.12f) / 0.8f));
                flare.intensity = flareIntensity * k;
            }
            if (_burnT < 0f)
                return;
            _burnT += dt;
            float k2 = Mathf.Clamp01(_burnT / burnTime);
            thrown.localScale = _thrownScale * Mathf.Lerp(1f, 0.35f, k2);
            Tint(k2);
            if (_burnT >= burnTime)
            {
                _burnT = -1f;
                thrown.gameObject.SetActive(false);
            }
        }

        private void Tint(float k)
        {
            if (_thrownRenderer == null)
                return;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, Color.Lerp(Color.white, new Color(0.08f, 0.06f, 0.05f), Mathf.Pow(k, 0.7f)));
            _thrownRenderer.SetPropertyBlock(_block);
        }
    }
}
