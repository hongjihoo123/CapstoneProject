using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "OrbitProjectile", menuName = "KYR/Relic/Effect/Orbit Projectile")]
    public class OrbitProjectileEffect : RelicEffect, IProjectileMotionSource
    {
        [SerializeField, Min(1)] private int rings = 1;
        [SerializeField] private float radius = 2.5f;
        [SerializeField] private float ringGap = 1.2f;
        [SerializeField] private float angularSpeed = 240f;
        [SerializeField] private float expandSpeed = 10f;
        [SerializeField] private float settleRate = 8f;
        [SerializeField] private float orbitTime = 4f;
        [SerializeField] private bool endless;
        [SerializeField, Min(1)] private int maxOrbs = 100;

        private sealed class Orb
        {
            public SkillProjectile Projectile;
            public OrbitMotion Motion;
            public int Ring;
        }

        private readonly List<Orb> _orbs = new();
        private List<Orb>[] _rings;
        private Transform _center;
        private float _spin;
        private float _spinTime;
        private int _prunedFrame = -1;

        public override void OnEquip(RelicContext context)
        {
            _center = context.Player != null ? context.Player.transform : null;
            _spin = 0f;
            _spinTime = Time.time;
            _rings = new List<Orb>[Mathf.Max(1, rings)];
            for (int i = 0; i < _rings.Length; i++)
                _rings[i] = new List<Orb>();
            ProjectileMotionHub.Add(this);
        }

        public override void OnUnequip(RelicContext context)
        {
            ProjectileMotionHub.Remove(this);
            _orbs.Clear();
            _rings = null;
            _center = null;
        }

        private void OnDestroy() => ProjectileMotionHub.Remove(this);

        public int Priority => 100;

        private float BaseAngle
        {
            get
            {
                float now = Time.time;
                if (now > _spinTime)
                {
                    float scale = Mathf.Max(0.1f, SkillUpgrades.Multiplier(SkillUpgradeKind.ProjectileSpeed));
                    _spin += angularSpeed * Mathf.Deg2Rad * scale * (now - _spinTime);
                    _spinTime = now;
                }
                return _spin;
            }
        }

        public ISkillProjectileMotion Create(SkillProjectile projectile, ref SkillProjectile.Settings settings)
        {
            if (_center == null || _rings == null)
                return null;

            Prune(true);
            while (_orbs.Count >= maxOrbs)
            {
                Orb oldest = _orbs[0];
                oldest.Projectile.End();
                Remove(oldest);
            }

            int ring = 0;
            for (int i = 1; i < _rings.Length; i++)
            {
                if (_rings[i].Count < _rings[ring].Count)
                    ring = i;
            }

            var orb = new Orb { Projectile = projectile, Ring = ring };
            orb.Motion = new OrbitMotion(this, orb, radius + ringGap * ring, projectile.Position, projectile.Direction);
            _orbs.Add(orb);
            _rings[ring].Add(orb);
            return orb.Motion;
        }

        private void Prune(bool force = false)
        {
            if (!force && _prunedFrame == Time.frameCount)
                return;

            _prunedFrame = Time.frameCount;
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                if (_orbs[i].Projectile.Finished)
                    Remove(_orbs[i]);
            }
        }

        private void Remove(Orb orb)
        {
            _orbs.Remove(orb);
            if (_rings != null && orb.Ring < _rings.Length)
                _rings[orb.Ring].Remove(orb);
        }

        private float SlotOffset(Orb orb, float fallback)
        {
            Prune();
            if (_rings == null)
                return fallback;

            List<Orb> ring = _rings[orb.Ring];
            int index = ring.IndexOf(orb);
            return index < 0 ? fallback : index * Mathf.PI * 2f / ring.Count;
        }

        private sealed class OrbitMotion : ISkillProjectileMotion
        {
            private readonly OrbitProjectileEffect _owner;
            private readonly Orb _orb;
            private readonly float _radius;
            private float _offset;
            private float _angle;
            private float _current;
            private float _time;

            public OrbitMotion(OrbitProjectileEffect owner, Orb orb, float radius, Vector3 origin, Vector3 direction)
            {
                _owner = owner;
                _orb = orb;
                _radius = radius;

                Vector3 offset = origin - owner._center.position;
                offset.y = 0f;
                if (offset.sqrMagnitude < 0.04f)
                    offset = direction * 0.2f;

                _angle = Mathf.Atan2(offset.z, offset.x);
                _offset = _angle - owner.BaseAngle;
                _current = offset.magnitude;
            }

            public SkillProjectileStep Step(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction)
            {
                next = position;
                direction = Tangent(_angle);

                if (_owner == null || _owner._center == null)
                    return SkillProjectileStep.Release;

                _time += deltaTime;
                if (!_owner.endless && _time >= _owner.orbitTime)
                {
                    _owner.Remove(_orb);
                    return SkillProjectileStep.Release;
                }

                float target = _owner.SlotOffset(_orb, _offset);
                float delta = Mathf.DeltaAngle(_offset * Mathf.Rad2Deg, target * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                _offset += delta * (1f - Mathf.Exp(-_owner.settleRate * deltaTime));

                _angle = _owner.BaseAngle + _offset;
                _current = Mathf.MoveTowards(_current, _radius, _owner.expandSpeed * deltaTime);

                Vector3 center = _owner._center.position;
                next = new Vector3(center.x + Mathf.Cos(_angle) * _current, position.y, center.z + Mathf.Sin(_angle) * _current);
                direction = Tangent(_angle);
                return SkillProjectileStep.Move;
            }

            private static Vector3 Tangent(float angle) => new(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }
    }
}
