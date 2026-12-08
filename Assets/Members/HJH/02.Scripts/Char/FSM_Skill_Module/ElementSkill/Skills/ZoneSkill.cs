using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill
{
    [CreateAssetMenu(menuName = "Skill/Element/Zone (장판)")]
    public class ZoneSkill : ElementSkillBase
    {
        [Header("장판")]
        [SerializeField, Tooltip("켜면 커서 말고 내 자리에 깔림")] private bool aroundSelf;
        [SerializeField, Tooltip("커서 최대 거리")] private float range = 6f;
        [SerializeField] private float radius = 3f;
        [SerializeField, Tooltip("장판 유지 시간")] private float zoneTime = 4f;
        [SerializeField, Tooltip("몇 초마다 판정")] private float interval = 1f;
        [SerializeField, Tooltip("켜면 장판이 나를 따라다님 (불의 장막)")] private bool followSelf;
        [SerializeField, Tooltip("판정마다 화면 흔들림 (지진). 0 = 없음")] private float pulseShake;
        [SerializeField, Tooltip("0 = 안에 있는 적 전부. 1 이상 = 판정마다 안에서 무작위 N명만 (번개가 떨어짐, 폭풍)")] private int strikesPerPulse;
        [SerializeField, Tooltip("무작위로 맞을 때 그 자리 터지는 범위")] private float strikeRadius = 1.2f;
        [SerializeField, Tooltip("켜면 적을 장판 중심이 아니라 나(시전자)에게서 먼 쪽으로 밂 (역풍: 내 앞에서 맞바람)")] private bool pushFromCaster;
        [SerializeField, Tooltip("적 투사체 막기 (장막)")] private bool blockProjectiles;
        [SerializeField, Tooltip("장판 깔려 있는 동안 계속 붙어 있는 이펙트 (바닥 불길, 소용돌이 등)")] private FxSlot zoneFx = new();

        [Header("내가 안에 있으면 (판정마다)")]
        [SerializeField] private List<SelfEffect> onSelf = new();
        [SerializeField, Tooltip("나한테 효과 들어갈 때 내 몸에서")] private FxSlot selfFx = new();

        protected override IReadOnlyList<SelfEffect> SelfEffects => onSelf;

        protected override CastMotion DefaultMotion => CastMotion.Ground;

        protected override ISkillExecution Cast(ElementSkillCast cast)
        {
            Vector3 center = cast.Target(range, aroundSelf);
            cast.PlayCast(center - cast.Position);
            cast.Context.Run(new Zone(this, cast, center));
            return null;
        }

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 position = context.Transform.position;
            if (!aroundSelf)
                preview.RangeCircle(position, range);
            Vector3 direction = SkillAim.Resolve(context, 0f, range, out float distance);
            preview.Circle(aroundSelf ? position : position + direction * distance, radius);
        }

        protected override void DescribeShape(List<SkillStat> stats)
        {
            stats.Add(new SkillStat("범위", $"{radius:0.#}m"));
            stats.Add(new SkillStat("사거리", aroundSelf ? "자신 주변" : $"{range:0.#}m"));
            stats.Add(new SkillStat("유지", $"{zoneTime:0.#}초 ({interval:0.##}초마다)"));
            if (blockProjectiles)
                stats.Add(new SkillStat("투사체", "막음"));
        }

        private sealed class Zone : ISkillTimedEffect
        {
            private readonly ZoneSkill _skill;
            private readonly ElementSkillCast _cast;
            private readonly FxHandle _circle;
            private readonly FxHandle _body;
            private Vector3 _center;
            private float _elapsed;
            private float _nextPulse;

            public Zone(ZoneSkill skill, ElementSkillCast cast, Vector3 center)
            {
                _skill = skill;
                _cast = cast;
                _center = cast.Ground(center);
                if (!cast.Skill.HideMagicCircle)
                {
                    _circle = Fx.MagicCircle(_center, skill.radius, cast.Color);
                    _circle.SetValue(1f);
                    _circle.SetSpeed(60f);
                }
                _body = cast.Hold(skill.zoneFx, _center, cast.Context.AimDirection, skill.radius / ElementSkillCast.AuthoredRadius);
            }

            public bool Tick(float deltaTime)
            {
                _elapsed += deltaTime;
                if (_skill.followSelf)
                {
                    _center = _cast.Ground(_cast.Position);
                    _circle?.MoveTo(_center);
                    _body?.MoveTo(_center);
                }
                AttackAreaBus.Raise(AttackArea.Circle(AttackAreaKind.Skill, _center, _skill.radius, 0.02f));

                if (_skill.blockProjectiles)
                    ProjectileBlock.Sweep(_cast, Inside, null);

                if (_elapsed >= _nextPulse)
                {
                    _nextPulse += Mathf.Max(0.05f, _skill.interval);
                    Pulse();
                }

                if (_elapsed < _skill.zoneTime)
                    return true;

                _circle?.Kill();
                _body?.Kill();
                return false;
            }

            private bool Inside(Vector3 point)
            {
                Vector3 offset = point - _center;
                if (offset.y < -0.5f || offset.y > 6f)
                    return false;
                offset.y = 0f;
                return offset.sqrMagnitude <= _skill.radius * _skill.radius;
            }

            private void Pulse()
            {
                if (_skill.strikesPerPulse <= 0)
                    _cast.PlayImpact(_center, _skill.radius * 0.8f);
                if (_skill.pulseShake > 0f)
                    _cast.Context.PlayShake(_skill.pulseShake, Mathf.Min(0.3f, _skill.interval));

                IReadOnlyList<IDamageable> inside = _cast.Context.OverlapSphere(_center + Vector3.up * 0.5f, _skill.radius);
                if (_skill.strikesPerPulse > 0)
                    Strike(inside);
                else
                {
                    Vector3 origin = _skill.pushFromCaster ? _cast.Position : _center;
                    foreach (IDamageable target in inside)
                    {
                        Vector3 push = ElementSkillCast.PositionOf(target, _center) - origin;
                        push.y = 0f;
                        _cast.HitAgain(target, push.sqrMagnitude > 0.01f ? push : _cast.Context.AimDirection);
                    }
                }

                Vector3 me = _cast.Position - _center;
                me.y = 0f;
                if (me.sqrMagnitude <= _skill.radius * _skill.radius)
                    _cast.ApplySelf(_skill.onSelf, _skill.selfFx);
            }

            private void Strike(IReadOnlyList<IDamageable> inside)
            {
                var pool = new List<IDamageable>(inside);
                if (pool.Count == 0)
                {
                    Vector2 random = Random.insideUnitCircle * _skill.radius * 0.8f;
                    Vector3 empty = _cast.Ground(_center + new Vector3(random.x, 0f, random.y));
                    Fx.Beam(empty + Vector3.up * 9f, empty, _cast.Color, 0.35f, 0.2f);
                    _cast.Play(_cast.Skill.ImpactFx, empty, Vector3.forward, _skill.strikeRadius / ElementSkillCast.AuthoredRadius);
                    return;
                }

                for (int i = 0; i < _skill.strikesPerPulse && pool.Count > 0; i++)
                {
                    int pick = Random.Range(0, pool.Count);
                    IDamageable target = pool[pick];
                    pool.RemoveAt(pick);
                    Vector3 at = _cast.Ground(ElementSkillCast.PositionOf(target, _center));
                    Fx.Beam(at + Vector3.up * 9f, at + Vector3.up, _cast.Color, 0.4f, 0.22f);
                    _cast.Play(_cast.Skill.ImpactFx, at, Vector3.forward, _skill.strikeRadius / ElementSkillCast.AuthoredRadius);
                    foreach (IDamageable near in _cast.Context.OverlapSphere(at + Vector3.up * 0.5f, _skill.strikeRadius))
                        _cast.HitAgain(near, ElementSkillCast.PositionOf(near, at) - at);
                    _cast.Feel(1, groundSlam: true, size: _skill.strikeRadius);
                }
            }
        }
    }
}
