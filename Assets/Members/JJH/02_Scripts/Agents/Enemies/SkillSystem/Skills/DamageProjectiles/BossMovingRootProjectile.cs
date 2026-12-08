using System.Collections;
using Assets.Members.HJH._02.Scripts.Char.Audio;
using Members.JJH._02_Scripts.Agents.Effects;
using Members.JJH._02_Scripts.Systems.ObjectPoolSystem.Runtime;
using RobotWeapons;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles
{
    [RequireComponent(typeof(Rigidbody))]
    public class BossMovingRootProjectile : PoolableMono, IBlockableProjectile
    {
        public Vector3 Position => transform.position;
        public Vector3 Heading => _direction;
        public Transform Source => _owner != null ? _owner.transform : null;

        private void OnEnable() => BlockableProjectiles.Add(this);
        private void OnDisable() => BlockableProjectiles.Remove(this);

        public void Block()
        {
            _hasHit = true;
            _poolInitializer.Push(this);
        }

        [Header("Moving Root Setting")]
        [SerializeField] private float lifeTime = 5f;
        [SerializeField] private PlayParticleVfx particleVfx;
        [field: SerializeField] public SoundCue sound { get; private set; }

        private PoolInitializer _poolInitializer;
        private Coroutine _lifeCoroutine;

        private Rigidbody _rigidbody;
        private GameObject _owner;
        private Vector3 _direction;

        private float _speed;
        private float _maxSpeed;
        private float _acceleration;
        private float _damage;
        private bool _initialized;
        private bool _hasHit;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.useGravity = false;

            _poolInitializer = FindFirstObjectByType<PoolInitializer>();
        }

        private void FixedUpdate()
        {
            if (!_initialized)
                return;

            _speed = Mathf.MoveTowards(_speed, _maxSpeed, _acceleration * Time.fixedDeltaTime);
            _rigidbody.linearVelocity = _direction * _speed;
        }

        public void Initialize(Vector3 direction, float speed, float maxSpeed, float acceleration,
    float damage, GameObject owner)
        {
            _owner = owner;
            _direction = direction.normalized;
            _speed = speed;
            _maxSpeed = maxSpeed;
            _acceleration = acceleration;
            _damage = damage;
            _initialized = true;

            _rigidbody.linearVelocity = _direction * _speed;

            SoundManager.Play(sound, transform.position);

            if (particleVfx != null)
                particleVfx.PlayVfx();

            _lifeCoroutine = StartCoroutine(LifeCoroutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            Hit(other);
        }

        private void Hit(Collider other)
        {
            if (!_initialized || _hasHit || other.transform.IsChildOf(_owner.transform))
                return;

            if (!other.TryGetComponent<IDamageable>(out var damageable))
                damageable = other.GetComponentInParent<IDamageable>();

            if (damageable == null || !damageable.IsAlive)
                return;

            _hasHit = true;
            damageable.TakeDamage(_damage, _owner);
            _poolInitializer.Push(this);
        }

        private IEnumerator LifeCoroutine()
        {
            yield return new WaitForSeconds(lifeTime);
            _poolInitializer.Push(this);
        }

        public override void ResetItem()
        {
            if (_lifeCoroutine != null)
            {
                StopCoroutine(_lifeCoroutine);
                _lifeCoroutine = null;
            }

            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;

            _owner = null;
            _direction = Vector3.zero;
            _speed = 0f;
            _maxSpeed = 0f;
            _acceleration = 0f;
            _damage = 0f;
            _initialized = false;
            _hasHit = false;
        }
    }
}