
using Members.JJH._02_Scripts.Agents.Effects;
using RobotWeapons;
using UnityEngine;

namespace Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.DamageProjectiles
{
    public class PoisonArea : MonoBehaviour
    {
        [Header("Poison Settings")]
        [SerializeField] private float damageInterval = 0.5f;
        [SerializeField] private LayerMask targetLayer;
        [SerializeField] private PlayParticleVfx particleVfx;

        private GameObject _owner;
        private float _damage;
        private float _nextDamageTime;
        private float _radius = 1f;

        public void Initialize(GameObject owner, float radius, float damage,
                               float duration, float interval)
        {
            _owner = owner;
            _damage = damage;
            damageInterval = interval;
            _radius = radius;

            _nextDamageTime = Time.time;

            if (particleVfx != null)
            {
                particleVfx.PlayVfx();
                particleVfx.gameObject.transform.localScale = new Vector3(radius, 1, radius);
            }

            Destroy(gameObject, duration);
        }

        private void Update()
        {
            if (Time.time < _nextDamageTime)
                return;

            Collider[] colliders = Physics.OverlapSphere(transform.position, _radius,
                                                                targetLayer, QueryTriggerInteraction.Collide);

            foreach (Collider other in colliders)
            {
                if (other.transform.IsChildOf(_owner.transform))
                    continue;

                if (!other.TryGetComponent<IDamageable>(out var damageable))
                    damageable = other.GetComponentInParent<IDamageable>();

                if (damageable == null || !damageable.IsAlive)
                    continue;

                damageable.TakeDamage(_damage, _owner);
                _nextDamageTime = Time.time + damageInterval;
                break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
