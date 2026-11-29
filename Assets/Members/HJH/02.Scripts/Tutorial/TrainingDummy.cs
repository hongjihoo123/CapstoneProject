using Assets.Members.HJH._02.Scripts.Char.Audio;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Transform visual;

        [Header("맞을 때")]
        [SerializeField, Tooltip("맞을 때 기우는 힘")] private float kick = 300f;
        [SerializeField] private float stiffness = 190f;
        [SerializeField] private float damping = 7f;
        [SerializeField, Tooltip("눌렸다 튀는 정도")] private float squash = 0.22f;
        [SerializeField, Tooltip("맞은 방향으로 밀리는 거리")] private float shove = 0.22f;
        [SerializeField, Tooltip("맞을 때 좌우로 도는 힘")] private float twist = 320f;
        [SerializeField] private float hitStop = 0.035f;
        [SerializeField] private float hitShake = 0.1f;
        [SerializeField] private Material strawChip;
        [SerializeField] private Material woodChip;
        [SerializeField] private SoundCue hitSound = new();

        [Header("부서질 때")]
        [SerializeField, Range(0f, 360f), Tooltip("파편이 맞은 반대쪽으로 퍼지는 전체 각도")] private float spreadAngle = 45f;
        [SerializeField, Min(1)] private int breakPieces = 190;
        [SerializeField] private float breakSpeed = 5.5f;
        [SerializeField] private float debrisLife = 2.6f;
        [SerializeField] private float breakHitStop = 0.1f;
        [SerializeField] private float breakShake = 0.5f;
        [SerializeField] private GameObject breakFx;
        [SerializeField] private SoundCue breakSound = new();

        private const float ChestHeight = 1.15f;

        private AbstractEnemy _enemy;
        private Transform _player;
        private float _lastHealth = -1f;
        private float _angle, _speed;
        private float _bend, _bendSpeed;
        private float _yaw, _yawSpeed;
        private float _lastStopTime = -99f;
        private Vector3 _axis = Vector3.right;
        private Vector3 _away = Vector3.forward;
        private Vector3 _home, _scale;
        private bool _broken;

        private void Awake()
        {
            _enemy = GetComponent<AbstractEnemy>();
            if (visual == null)
                return;
            _home = visual.localPosition;
            _scale = visual.localScale;
        }

        private void Update()
        {
            if (_broken || _enemy == null || visual == null || _enemy.Health == null)
                return;

            float health = _enemy.Health.CurrentHealth;
            if (_lastHealth < 0f)
            {
                if (health > 0f)
                    _lastHealth = health;
                return;
            }

            if (health < _lastHealth)
            {
                Aim();
                if (health <= 0f)
                {
                    Break();
                    return;
                }
                React((_lastHealth - health) / Mathf.Max(1f, _enemy.EnemyData.Health));
            }
            _lastHealth = health;

            Animate(Time.deltaTime);
        }

        private void React(float damageRatio)
        {
            float power = Mathf.Clamp(damageRatio * 4f, 0.35f, 1f);
            float side = Random.value < 0.5f ? -1f : 1f;
            _speed = Mathf.Min(_speed + kick * (0.5f + power), kick * 2f);
            _yawSpeed = side * twist * (0.4f + power);
            _bend = Mathf.Min(1f, _bend + 0.5f + power * 0.5f);
            _bendSpeed = 0f;

            Vector3 chest = transform.position + Vector3.up * ChestHeight - _away * 0.3f;
            DummyDebris debris = DummyDebris.Create(transform.position, spreadAngle);
            debris.Chips(strawChip, chest, _away, 7 + Mathf.RoundToInt(power * 12f), 4f, new Vector3(0.055f, 0.055f, 0.3f), 0.9f);
            debris.Chips(woodChip, chest, _away, 2 + Mathf.RoundToInt(power * 4f), 3.4f, new Vector3(0.15f, 0.08f, 0.14f), 0.9f);

            SoundManager.Play(hitSound, chest, 0.6f + power * 0.4f, 1.1f - power * 0.25f);

            if (Time.unscaledTime - _lastStopTime < 0.12f)
                return;
            _lastStopTime = Time.unscaledTime;
            HitFeel.Play(hitStop * (0.5f + power), hitShake * (0.5f + power));
        }

        private void Animate(float dt)
        {
            dt = Mathf.Min(dt, 0.033f);
            _speed += (-_angle * stiffness - _speed * damping) * dt;
            _angle += _speed * dt;
            _yawSpeed += (-_yaw * stiffness * 0.6f - _yawSpeed * damping) * dt;
            _yaw += _yawSpeed * dt;
            _bendSpeed += (-_bend * 520f - _bendSpeed * 16f) * dt;
            _bend += _bendSpeed * dt;

            float angle = Mathf.Clamp(_angle, -40f, 40f);
            visual.localRotation = Quaternion.AngleAxis(angle, _axis) * Quaternion.Euler(0f, _yaw, 0f);
            float s = _bend * squash;
            visual.localScale = Vector3.Scale(_scale, new Vector3(1f + s, 1f - s, 1f + s));
            visual.localPosition = _home + transform.InverseTransformDirection(_away) * (Mathf.Max(0f, _bend) * shove);
        }

        private void Break()
        {
            _broken = true;
            Vector3 center = transform.position + Vector3.up * ChestHeight;

            Crumble(DummyDebris.Create(transform.position, spreadAngle));
            visual.gameObject.SetActive(false);

            if (breakFx != null)
                Destroy(Instantiate(breakFx, center, Quaternion.LookRotation(_away)), 3f);

            SoundManager.Play(breakSound, center);
            HitFeel.Play(breakHitStop, breakShake);

            if (TryGetComponent(out Collider body))
                body.enabled = false;
            Invoke(nameof(Remove), 1.5f);
        }

        private void Crumble(DummyDebris debris)
        {
            MeshFilter[] filters = visual.GetComponentsInChildren<MeshFilter>();
            float total = 0f;
            foreach (MeshFilter filter in filters)
                total += DummyDebris.SurfaceArea(filter);

            foreach (MeshFilter filter in filters)
            {
                if (!filter.TryGetComponent(out MeshRenderer part))
                    continue;

                Material material = part.sharedMaterial;
                int count = Mathf.CeilToInt(breakPieces * DummyDebris.SurfaceArea(filter) / Mathf.Max(0.01f, total));
                Vector3 size = material == strawChip ? new Vector3(0.05f, 0.05f, 0.24f) : new Vector3(0.12f, 0.07f, 0.15f);
                debris.Crumble(filter, material, _away, count, breakSpeed, size, debrisLife);
            }
        }

        private void Remove() => _enemy.Dead();

        private void Aim()
        {
            if (_player == null)
            {
                PlayerAgent player = FindFirstObjectByType<PlayerAgent>();
                _player = player != null ? player.transform : null;
            }

            Vector3 away = _player != null ? transform.position - _player.position : transform.forward;
            away.y = 0f;
            _away = away.sqrMagnitude < 0.01f ? transform.forward : away.normalized;
            _axis = transform.InverseTransformDirection(Vector3.Cross(Vector3.up, _away));
        }
    }
}
