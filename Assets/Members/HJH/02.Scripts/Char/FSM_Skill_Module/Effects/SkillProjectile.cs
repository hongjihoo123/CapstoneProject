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
            public ISkillProjectileMotion Motion;
            public float DamageScale;
        }

        public delegate void LaunchHandler(SkillProjectile projectile, ref Settings settings);

        public static event LaunchHandler Launching;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Launching = null;

        private const float LiftFadeDistance = 3f;

        private readonly ISkillContext _context;
        private readonly Settings _settings;
        private readonly SkillSlotId? _slot;
        private readonly float _sizeScale;
        private readonly Action<IDamageable, Vector3> _onHit;
        private readonly Action<Vector3> _onFinish;
        private readonly HashSet<IDamageable> _hit = new();
        private readonly float _damageScale;
        private ISkillProjectileMotion _motion;
        private Vector3 _direction;
        private Vector3 _position;
        private float _travelled;
        private float _waited;
        private float _hover;
        private bool _hoverKnown;
        private int _pierceLeft;
        private bool _ended;
        private FxHandle _orb;

        public bool Finished { get; private set; }
        public Vector3 Position => _position;
        public Vector3 Direction => _direction;
        public SkillData Skill => _settings.Skill;
        public SkillSlotId? Slot => _slot;
        public ISkillContext Context => _context;
        public float Speed => _settings.Speed;

        public void ForgetHits() => _hit.Clear();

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
            _onHit = onHit;
            _onFinish = onFinish;
            _position = origin;
            direction.y = 0f;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            Launching?.Invoke(this, ref settings);
            _settings = settings;
            _motion = settings.Motion;
            _damageScale = settings.DamageScale > 0f ? settings.DamageScale : 1f;
            _pierceLeft = settings.Pierce
                ? int.MaxValue
                : Mathf.Max(0, Mathf.RoundToInt(SkillUpgrades.Bonus(SkillUpgradeKind.PierceCount, settings.Skill)));
        }

        public void End()
        {
            if (Finished)
                return;

            _ended = true;
            Finished = true;
            _orb?.Kill();
        }

        public bool Tick(float deltaTime)
        {
            if (_ended)
                return false;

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

            if (_motion != null)
            {
                SkillProjectileStep step = _motion.Step(deltaTime, _position, out Vector3 target, out Vector3 heading);
                if (step == SkillProjectileStep.Move)
                    return Steer(target, heading);

                _motion = null;
                SetDirection(heading);
                if (step == SkillProjectileStep.Finish)
                    return Finish(_position);
            }

            float remaining = Mathf.Min(_settings.Speed * deltaTime, _settings.MaxDistance - _travelled);
            bool blocked = false;
            Vector3 from = _position;

            while (remaining > 0.0001f && !blocked)
            {
                float step = Mathf.Min(GroundTrace.StepLength, remaining);
                blocked = GroundTrace.Step(_context, _position, _direction, step, _hover, out Vector3 next);

                if (HitAlong(next, out Vector3 point))
                {
                    _settings.Moved?.Invoke(from, point);
                    return Finish(point);
                }

                _position = next;
                _travelled += step;
                remaining -= step;
            }

            return EndStep(from, blocked || _travelled >= _settings.MaxDistance - 0.0001f);
        }

        private bool Steer(Vector3 target, Vector3 heading)
        {
            SetDirection(heading);
            Vector3 from = _position;
            Vector3 delta = target - _position;
            delta.y = 0f;
            float remaining = delta.magnitude;
            Vector3 path = remaining > 0.0001f ? delta / remaining : _direction;
            bool blocked = false;

            while (remaining > 0.0001f && !blocked)
            {
                float step = Mathf.Min(GroundTrace.StepLength, remaining);
                blocked = GroundTrace.Step(_context, _position, path, step, _hover, out Vector3 next);

                if (HitAlong(next, out Vector3 point))
                {
                    _settings.Moved?.Invoke(from, point);
                    return Finish(point);
                }

                _position = next;
                remaining -= step;
            }

            return EndStep(from, blocked);
        }

        private bool HitAlong(Vector3 next, out Vector3 point)
        {
            foreach (IDamageable target in _context.OverlapCapsule(_position, next, _settings.Radius))
            {
                if (ReferenceEquals(target, _settings.Ignore) || !_hit.Add(target))
                    continue;

                point = PointOf(target, next);
                using (SkillDamageScale.Push(_damageScale))
                    _onHit?.Invoke(target, point);
                SkillEvents.RaiseProjectileHit(new SkillEventInfo(_settings.Skill, _slot, point, _direction, target));

                if (_pierceLeft <= 0)
                    return true;
                _pierceLeft--;
            }

            point = next;
            return false;
        }

        private bool EndStep(Vector3 from, bool done)
        {
            _settings.Moved?.Invoke(from, _position);
            UpdateOrb();
            AttackAreaBus.Raise(AttackArea.Circle(AttackAreaKind.Skill, _position, _settings.Radius, 0.02f));
            return done ? Finish(_position) : true;
        }

        private void SetDirection(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                _direction = direction.normalized;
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
            Finished = true;
            if (_orb != null)
            {
                _orb.MoveTo(Shown(point));
                _orb.Kill();
            }

            using (SkillDamageScale.Push(_damageScale))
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
