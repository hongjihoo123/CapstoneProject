using RobotWeapons;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles
{
    [RequireComponent(typeof(Rigidbody))]
    public class BossDamageProjectile : MonoBehaviour, IBlockableProjectile
    {
        public Vector3 Position => transform.position;
        public Vector3 Heading => _rigidbody.linearVelocity.normalized;
        public Transform Source => _owner != null ? _owner.transform : null;

        private void OnEnable() => BlockableProjectiles.Add(this);
        private void OnDisable() => BlockableProjectiles.Remove(this);

        public void Block()
        {
            _initialized = false;
            Destroy(gameObject);
        }

        [SerializeField] private float lifeTime = 5f;

        private Rigidbody _rigidbody;
        private GameObject _owner;
        private float _damage;
        private bool _initialized;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        public void Initialize(Vector3 direction, float speed, float damage, GameObject owner)
        {
            _owner = owner;
            _damage = damage;
            _initialized = true;

            _rigidbody.linearVelocity = direction.normalized * speed;

            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            Debug.Log($"가시 투사체 Trigger 충돌: {other.name}");

            if (!_initialized || other.transform.IsChildOf(_owner.transform))
                return;

            if (!other.TryGetComponent<IDamageable>(out var damageable))
                damageable = other.GetComponentInParent<IDamageable>();

            if (damageable != null && damageable.IsAlive)
                damageable.TakeDamage(_damage, _owner);

            Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            Debug.Log($"가시 투사체 Collision 충돌: {collision.gameObject.name}");

            if (!_initialized || collision.transform.IsChildOf(_owner.transform))
                return;

            if (!collision.transform.TryGetComponent<IDamageable>(out var damageable))
                damageable = collision.transform.GetComponentInParent<IDamageable>();

            if (damageable != null && damageable.IsAlive)
                damageable.TakeDamage(_damage, _owner);

            Destroy(gameObject);
        }
    }
}