using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using RobotWeapons;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "DelayedShot", menuName = "KYR/Relic/Effect/Delayed Shot")]
    public class DelayedShotEffect : RelicEffect, IProjectileMotionModifier
    {
        [SerializeField] private float holdTime = 0.3f;
        [SerializeField] private float speedScale = 2f;
        [SerializeField] private float damageScale = 2f;
        [SerializeField] private float searchRange = 12f;

        public int Order => 200;

        public override void OnEquip(RelicContext context) => ProjectileMotionHub.Add(this);

        public override void OnUnequip(RelicContext context) => ProjectileMotionHub.Remove(this);

        private void OnDestroy() => ProjectileMotionHub.Remove(this);

        public ISkillProjectileMotion Wrap(SkillProjectile projectile, ref SkillProjectile.Settings settings, ISkillProjectileMotion inner)
        {
            settings.Speed *= speedScale;
            settings.DamageScale = (settings.DamageScale > 0f ? settings.DamageScale : 1f) * damageScale;
            return new DelayedMotion(this, projectile, inner, settings.Ignore, !settings.FixedDistance);
        }

        private sealed class DelayedMotion : ISkillProjectileMotion
        {
            private readonly SkillProjectile _projectile;
            private readonly ISkillProjectileMotion _inner;
            private readonly IDamageable _ignore;
            private readonly bool _retarget;
            private readonly float _holdTime;
            private readonly float _searchRange;
            private Vector3 _heading;
            private float _time;

            public DelayedMotion(DelayedShotEffect owner, SkillProjectile projectile, ISkillProjectileMotion inner,
                IDamageable ignore, bool retarget)
            {
                _projectile = projectile;
                _inner = inner;
                _ignore = ignore;
                _retarget = retarget;
                _holdTime = owner.holdTime;
                _searchRange = owner.searchRange;
                _heading = projectile.Direction;
            }

            public SkillProjectileStep Step(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction)
            {
                _time += deltaTime;
                if (_time < _holdTime)
                {
                    next = position;
                    direction = _heading;
                    return SkillProjectileStep.Move;
                }

                if (_inner != null)
                    return _inner.Step(deltaTime, position, out next, out direction);

                if (_retarget && Nearest(position) is Component target)
                {
                    Vector3 to = target.transform.position - position;
                    to.y = 0f;
                    if (to.sqrMagnitude > 0.0001f)
                        _heading = to.normalized;
                }

                next = position;
                direction = _heading;
                return SkillProjectileStep.Release;
            }

            private IDamageable Nearest(Vector3 position)
            {
                if (_projectile.Context == null)
                    return null;

                foreach (IDamageable candidate in _projectile.Context.OverlapCapsule(position, position, _searchRange))
                {
                    if (!ReferenceEquals(candidate, _ignore) && candidate is Component component && component != null && candidate.IsAlive)
                        return candidate;
                }

                return null;
            }
        }
    }
}
