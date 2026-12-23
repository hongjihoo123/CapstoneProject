using System;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects
{
    public sealed class SkillProjectile : ISkillTimedEffect
    {
        public struct Settings
        {
            public SkillData Skill;
            public bool FixedDistance;
            public float Speed;
            public float MaxDistance;
            public float Radius;
            public bool Pierce;
            public float Delay;
            public IDamageable Ignore;
            public Color Color;
            public float VisualSize;
            public GameObject TravelPrefab;
            public Color TravelColor;
            public Action<Vector3, Vector3> Moved;
            public FxLibrary Style;
            public float VisualLift;
        }

        private const float LiftFadeDistance = 3f;

        private readonly ISkillContext _context;
        private readonly Settings _settings;
        private readonly SkillSlotId? _slot;
        private readonly float _sizeScale;
        private readonly Vector3 _direction;
        private readonly Action<IDamageable, Vector3> _onHit;
        private readonly Action<Vector3> _onFinish;
        private readonly HashSet<IDamageable> _hit = new();
        private Vector3 _position;
        private float _travelled;
        private float _waited;
        private float _hover;
        private bool _hoverKnown;
        private FxHandle _orb;

        public SkillProjectile(ISkillContext context, Vector3 origin, Vector3 direction, Settings settings,
            Action<IDamageable, Vector3> onHit, Action<Vector3> onFinish = null)
        {
            _context = context;
            _slot = SkillUpgrades.SlotOf(settings.Skill);
            _sizeScale = SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileSize, settings.Skill);
            settings.Speed *= SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileSpeed, settings.Skill);
            settings.Radius *= _sizeScale;
            settings.VisualSize *= _sizeScale;
            if (!settings.FixedDistance)
                settings.MaxDistance *= SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileRange, settings.Skill);
            _settings = settings;
            _onHit = onHit;
            _onFinish = onFinish;
            _position = origin;
            direction.y = 0f;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        }

        public bool Tick(float deltaTime)
        {
            if (_waited < _settings.Delay)
            {
                _waited += deltaTime;
                return true;
            }

            if (!_hoverKnown)
            {
                _hover = GroundTrace.HoverOf(_context, _position);
                _hoverKnown = true;
                SkillEvents.RaiseProjectileFired(new SkillEventInfo(_settings.Skill, _slot, _position, _direction));
            }

            float remaining = Mathf.Min(_settings.Speed * deltaTime, _settings.MaxDistance - _travelled);
            bool blocked = false;
            Vector3 from = _position;

            while (remaining > 0.0001f && !blocked)
            {
                float step = Mathf.Min(GroundTrace.StepLength, remaining);
                blocked = GroundTrace.Step(_context, _position, _direction, step, _hover, out Vector3 next);

                foreach (IDamageable target in _context.OverlapCapsule(_position, next, _settings.Radius))
                {
                    if (ReferenceEquals(target, _settings.Ignore) || !_hit.Add(target))
                        continue;

                    Vector3 point = PointOf(target, next);
                    _onHit?.Invoke(target, point);
                    SkillEvents.RaiseProjectileHit(new SkillEventInfo(_settings.Skill, _slot, point, _direction, target));

                    if (!_settings.Pierce)
                    {
                        _settings.Moved?.Invoke(from, point);
                        return Finish(point);
                    }
                }

                _position = next;
                _travelled += step;
                remaining -= step;
            }

            _settings.Moved?.Invoke(from, _position);
            UpdateOrb();
            AttackAreaBus.Raise(AttackArea.Circle(AttackAreaKind.Skill, _position, _settings.Radius, 0.02f));

            return blocked || _travelled >= _settings.MaxDistance - 0.0001f ? Finish(_position) : true;
        }

        private void UpdateOrb()
        {
            if (_settings.VisualSize <= 0f && _settings.TravelPrefab == null)
                return;

            Vector3 shown = Shown(_position);
            if (_orb == null)
            {
                using (FxLibrary.Use(_settings.Style))
                    _orb = _settings.TravelPrefab != null
                    ? Fx.HoldPrefab(_settings.TravelPrefab, shown, Quaternion.LookRotation(_direction), _sizeScale, _settings.TravelColor)
                    : Fx.Orb(shown, _settings.Color, _settings.VisualSize);
            }
            else
                _orb.MoveTo(shown);
        }

        private Vector3 Shown(Vector3 position) =>
            position + Vector3.up * (_settings.VisualLift * Mathf.Clamp01(1f - _travelled / LiftFadeDistance));

        private bool Finish(Vector3 point)
        {
            if (_orb != null)
            {
                _orb.MoveTo(Shown(point));
                _orb.Kill();
            }

            _onFinish?.Invoke(point);
            return false;
        }

        private Vector3 PointOf(IDamageable target, Vector3 fallback)
        {
            if (target is not Component component)
                return fallback;

            Vector3 point = component.transform.position;
            point.y = _position.y;
            return point;
        }
    }
}
