using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Player_1
{
    [CreateAssetMenu(menuName = "Skill/Dash")]
    public class DashSkillData : SkillData
    {
        [SerializeField] private float dashForce = 10f;
        [SerializeField, Tooltip("Dash toward WASD while moving (aim direction when standing still).")]
        private bool useMoveInputDirection = true;
        [SerializeField] private bool reloadOnDash = true;
        [SerializeField, Tooltip("건슬링어 연출: 출발 파동 + 조명 + 잔상")] private bool flashyFx;

        [Header("몸통 박치기 (0 = 없음)")]
        [SerializeField] private float ramDamage;
        [SerializeField] private float ramRadius = 1.8f;
        [SerializeField] private float ramKnockback = 2f;

        private float Force => dashForce * SkillUpgrades.Multiplier(SkillUpgradeKind.Range, this);

        public override void Execute(ISkillContext context)
        {
            Vector3 direction = ResolveDirection(context);
            context.Dash(direction, Force, Duration);
            if (ramDamage > 0f)
                context.Run(new Ram(this, context, direction));
            if (flashyFx)
                global::Assets.Members.HJH._02.Scripts.Char.Visual.GunnerFx.DashStart(context.Transform, direction, FxColor, Duration);

            if (reloadOnDash)
                context.Weapon?.InstantReload();
        }

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 start = context.Transform.position;
            preview.Path(start, start + ResolveDirection(context) * Force * Duration, 1f);
        }

        private sealed class Ram : ISkillTimedEffect
        {
            private readonly DashSkillData _data;
            private readonly ISkillContext _context;
            private readonly Vector3 _direction;
            private readonly System.Collections.Generic.HashSet<RobotWeapons.IDamageable> _hit = new();
            private float _elapsed;

            public Ram(DashSkillData data, ISkillContext context, Vector3 direction)
            {
                _data = data;
                _context = context;
                _direction = direction;
            }

            public bool Tick(float deltaTime)
            {
                _elapsed += deltaTime;
                Vector3 center = _context.Transform.position + Vector3.up;
                Vector3 side = Vector3.Cross(Vector3.up, _direction);
                foreach (RobotWeapons.IDamageable target in _context.OverlapSphere(center, _data.ramRadius))
                {
                    if (!_hit.Add(target) || target is not Component body)
                        continue;
                    float sign = Vector3.Dot(body.transform.position - center, side) >= 0f ? 1f : -1f;
                    _context.DealDamage(target, _data.ramDamage);
                    _context.Knockback(target, side * sign, _data.ramKnockback);
                }
                return _elapsed < _data.Duration;
            }
        }

        private Vector3 ResolveDirection(ISkillContext context)
        {
            if (!useMoveInputDirection)
                return context.AimDirection;

            SkillAim.TryMoveDirection(context, out Vector3 direction);
            return direction;
        }
    }
}
