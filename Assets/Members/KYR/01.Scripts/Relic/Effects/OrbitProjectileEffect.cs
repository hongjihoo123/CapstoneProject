using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "OrbitProjectile", menuName = "KYR/Relic/Effect/Orbit Projectile")]
    public class OrbitProjectileEffect : RelicEffect
    {
        [SerializeField, Min(1)] private int rings = 1;
        [SerializeField] private float radius = 2.5f;
        [SerializeField] private float ringGap = 1.2f;
        [SerializeField] private float angularSpeed = 240f;
        [SerializeField] private float expandSpeed = 10f;
        [SerializeField] private float orbitTime = 1.5f;
        [SerializeField] private bool endless;
        [SerializeField, Min(1)] private int maxOrbs = 100;

        private readonly List<SkillProjectile> _orbs = new();
        private Transform _center;
        private int _launched;

        public override void OnEquip(RelicContext context)
        {
            _center = context.Player != null ? context.Player.transform : null;
            SkillProjectile.Launching += HandleLaunching;
        }

        public override void OnUnequip(RelicContext context)
        {
            SkillProjectile.Launching -= HandleLaunching;
            _orbs.Clear();
            _center = null;
        }

        private void OnDestroy() => SkillProjectile.Launching -= HandleLaunching;

        private void HandleLaunching(SkillProjectile projectile, ref SkillProjectile.Settings settings)
        {
            if (_center == null || settings.Motion != null || SkillUpgrades.SlotOf(settings.Skill) == null)
                return;

            _orbs.RemoveAll(orb => orb.Finished);
            while (_orbs.Count >= maxOrbs)
            {
                _orbs[0].End();
                _orbs.RemoveAt(0);
            }

            float ringRadius = radius + ringGap * (_launched++ % rings);
            settings.Motion = new OrbitMotion(this, ringRadius, projectile.Position, projectile.Direction);
            _orbs.Add(projectile);
        }

        private sealed class OrbitMotion : ISkillProjectileMotion
        {
            private readonly OrbitProjectileEffect _owner;
            private readonly float _radius;
            private float _angle;
            private float _current;
            private float _time;

            public OrbitMotion(OrbitProjectileEffect owner, float radius, Vector3 origin, Vector3 direction)
            {
                _owner = owner;
                _radius = radius;

                Vector3 offset = origin - owner._center.position;
                offset.y = 0f;
                if (offset.sqrMagnitude < 0.04f)
                    offset = direction * 0.2f;

                _angle = Mathf.Atan2(offset.z, offset.x);
                _current = offset.magnitude;
            }

            public bool Step(float deltaTime, Vector3 position, out Vector3 next, out Vector3 direction)
            {
                direction = new Vector3(-Mathf.Sin(_angle), 0f, Mathf.Cos(_angle));
                next = position;

                if (_owner == null || _owner._center == null)
                    return false;

                _time += deltaTime;
                if (!_owner.endless && _time >= _owner.orbitTime)
                    return false;

                _angle += _owner.angularSpeed * Mathf.Deg2Rad * deltaTime;
                _current = Mathf.MoveTowards(_current, _radius, _owner.expandSpeed * deltaTime);

                Vector3 center = _owner._center.position;
                next = new Vector3(center.x + Mathf.Cos(_angle) * _current, position.y, center.z + Mathf.Sin(_angle) * _current);
                direction = new Vector3(-Mathf.Sin(_angle), 0f, Mathf.Cos(_angle));
                return true;
            }
        }
    }
}
