using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using RobotWeapons;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "HomingProjectile", menuName = "KYR/Relic/Effect/Homing Projectile")]
    public class HomingProjectileEffect : RelicEffect, IProjectileMotionModifier
    {
        [SerializeField] private float range = 4f;
        [SerializeField, Range(0f, 180f)] private float sightAngle = 60f;
        [SerializeField] private float turnRate = 90f;
        [SerializeField] private float detourRange = 3f;
        [SerializeField] private float detourTurnRate = 300f;
        [SerializeField] private float detourTime = 0.8f;
        [SerializeField] private float leash = 5f;
        [SerializeField] private float returnSpeedScale = 1.6f;
        [SerializeField] private float returnTurnRate = 720f;
        [SerializeField] private float passDistance = 0.5f;
        [SerializeField] private float searchInterval = 0.1f;

        private bool _active;

        public override void OnEquip(RelicContext context)
        {
            _active = true;
            ProjectileMotionHub.Add(this);
        }

        public override void OnUnequip(RelicContext context)
        {
            _active = false;
            ProjectileMotionHub.Remove(this);
        }

        private void OnDestroy() => ProjectileMotionHub.Remove(this);

        public int Order => 100;

        public ISkillProjectileMotion Wrap(SkillProjectile projectile, ref SkillProjectile.Settings settings, ISkillProjectileMotion inner)
        {
            if (inner == null && settings.FixedDistance)
                return null;

            return new HomingMotion(this, projectile, inner, settings.Ignore, settings.MaxDistance);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private static Vector3 Turn(Vector3 from, Vector3 to, float degrees) =>
            Vector3.RotateTowards(from, to, degrees * Mathf.Deg2Rad, 0f);

        private static bool Valid(IDamageable target) =>
            target != null && target is Component component && component != null && target.IsAlive;

        private sealed class HomingMotion : ISkillProjectileMotion
        {
            private readonly HomingProjectileEffect _owner;
            private readonly SkillProjectile _projectile;
            private readonly ISkillProjectileMotion _inner;
            private readonly IDamageable _ignore;
            private readonly float _maxDistance;
            private readonly HashSet<IDamageable> _visited = new();
            private Vector3 _heading;
            private IDamageable _target;
            private float _travelled;
            private float _chaseTime;
            private float _searchTimer;
            private float _innerSpeed;
            private bool _returning;

            public HomingMotion(HomingProjectileEffect owner, SkillProjectile projectile, ISkillProjectileMotion inner,
                IDamageable ignore, float maxDistance)
            {
                _owner = owner;
                _projectile = projectile;
                _inner = inner;
                _ignore = ignore;
                _maxDistance = maxDistance;
                _heading = projectile.Direction;
            }

            private bool OwnerActive => _owner != null && _owner._active;

            private float Speed => _projectile.Speed;

            public SkillProjectileStep Step(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction) =>
                _inner == null ? Straight(deltaTime, position, out next, out direction) : Detour(deltaTime, position, out next, out direction);

            private SkillProjectileStep Straight(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction)
            {
                next = position;
                direction = _heading;

                if (_travelled >= _maxDistance - 0.0001f)
                    return SkillProjectileStep.Finish;

                if (OwnerActive)
                {
                    UpdateTarget(deltaTime, position, _heading, _owner.range);
                    if (_target != null)
                        _heading = Turn(_heading, Flat(TargetPosition(_target) - position).normalized, _owner.turnRate * deltaTime);
                }

                float step = Mathf.Min(Speed * deltaTime, _maxDistance - _travelled);
                _travelled += step;
                next = position + _heading * step;
                direction = _heading;
                return SkillProjectileStep.Move;
            }

            private SkillProjectileStep Detour(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction)
            {
                SkillProjectileStep innerStep = _inner.Step(deltaTime, position, out Vector3 slot, out Vector3 slotHeading);
                bool away = _target != null || _returning;

                if (innerStep != SkillProjectileStep.Move)
                {
                    next = position;
                    direction = away ? _heading : slotHeading;
                    return innerStep;
                }

                Vector3 toSlot = Flat(slot - position);

                if (!away)
                {
                    if (deltaTime > 0f)
                        _innerSpeed = Mathf.Max(Speed * 0.5f, toSlot.magnitude / deltaTime);
                    _heading = slotHeading;

                    if (OwnerActive)
                        UpdateTarget(deltaTime, position, slotHeading, _owner.detourRange);

                    if (_target == null)
                    {
                        next = slot;
                        direction = slotHeading;
                        return SkillProjectileStep.Move;
                    }

                    _chaseTime = 0f;
                }

                if (_target != null)
                {
                    _chaseTime += deltaTime;
                    Vector3 toTarget = Flat(TargetPosition(_target) - position);
                    bool giveUp = !Valid(_target) || !OwnerActive || _chaseTime > _owner.detourTime || toSlot.magnitude > _owner.leash;

                    if (giveUp || toTarget.magnitude <= _owner.passDistance)
                    {
                        _visited.Add(_target);
                        _target = null;
                        _returning = true;
                    }
                    else
                    {
                        _heading = Turn(_heading, toTarget.normalized, _owner.detourTurnRate * deltaTime);
                        next = position + _heading * (_innerSpeed * deltaTime);
                        direction = _heading;
                        return SkillProjectileStep.Move;
                    }
                }

                float returnStep = _innerSpeed * (_owner != null ? _owner.returnSpeedScale : 1.6f) * deltaTime;
                if (toSlot.magnitude <= Mathf.Max(returnStep, 0.3f))
                {
                    _returning = false;
                    _heading = slotHeading;
                    next = slot;
                    direction = slotHeading;
                    return SkillProjectileStep.Move;
                }

                float returnTurn = _owner != null ? _owner.returnTurnRate : 720f;
                _heading = Turn(_heading, toSlot.normalized, returnTurn * deltaTime);
                next = position + _heading * returnStep;
                direction = _heading;
                return SkillProjectileStep.Move;
            }

            private void UpdateTarget(float deltaTime, Vector3 position, Vector3 heading, float searchRange)
            {
                if (_target != null)
                {
                    if (Valid(_target) && Flat(TargetPosition(_target) - position).magnitude > _owner.passDistance)
                        return;

                    _visited.Add(_target);
                    _target = null;
                }

                _searchTimer -= deltaTime;
                if (_searchTimer > 0f)
                    return;

                _searchTimer = _owner.searchInterval;
                _target = Find(position, heading, searchRange);
            }

            private IDamageable Find(Vector3 position, Vector3 heading, float searchRange)
            {
                if (_projectile.Context == null)
                    return null;

                foreach (IDamageable candidate in _projectile.Context.OverlapCapsule(position, position, searchRange))
                {
                    if (ReferenceEquals(candidate, _ignore) || _visited.Contains(candidate) || !Valid(candidate))
                        continue;

                    Vector3 to = Flat(TargetPosition(candidate) - position);
                    if (to.sqrMagnitude < 0.0001f || Vector3.Angle(heading, to) > _owner.sightAngle)
                        continue;

                    return candidate;
                }

                return null;
            }

            private static Vector3 TargetPosition(IDamageable target) =>
                target is Component component && component != null ? component.transform.position : Vector3.zero;
        }
    }
}
