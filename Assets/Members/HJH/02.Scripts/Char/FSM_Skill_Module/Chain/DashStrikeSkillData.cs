using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEngine;
using UnityEngine.Serialization;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Chain
{
    [CreateAssetMenu(menuName = "Skill/Chain/Dash Strike")]
    public class DashStrikeSkillData : SkillData
    {
        [SerializeField] private float maxRange = 8f;
        [SerializeField] private float minRange = 1.5f;
        [SerializeField] private float dashDuration = 0.6f;
        [SerializeField, Range(0f, 1f)] private float endSlowdown = 0.3f;
        [SerializeField, Min(1), Tooltip("Total hits. The last one always lands at the destination; the rest are spread over the dash.")]
        private int tickCount = 3;
        [SerializeField] private float strikeRadius = 3f;
        [SerializeField, FormerlySerializedAs("strikeDamage")] private float damagePerTick = 15f;
        [SerializeField] private float rangeFlashDuration = 0.2f;
        [SerializeField] private GameObject spinEffectPrefab;

        protected override Color DefaultFxColor => new(1f, 0.55f, 0.25f);

        public override ISkillExecution Begin(ISkillContext context) => new Execution(this, context);

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 direction = SkillAim.Resolve(context, minRange, maxRange, out float distance);
            Vector3 start = context.Transform.position;
            Vector3 end = start + direction * distance;

            preview.RangeCircle(start, maxRange);
            preview.DirectionLine(start, start + direction * maxRange);

            preview.Path(start, end, strikeRadius * 2f);
            preview.Circle(end, strikeRadius);
        }

        private sealed class Execution : ISkillExecution
        {
            private readonly DashStrikeSkillData _data;
            private readonly ISkillContext _context;
            private int _dashTicksDone;
            private readonly int _tickCount;
            private readonly FxWhirl _whirl;
            private bool _landed;
            private Vector3 _direction;

            public Execution(DashStrikeSkillData data, ISkillContext context)
            {
                _data = data;
                _context = context;
                Vector3 direction = SkillAim.Resolve(context, data.minRange, data.maxRange, out float distance);
                _direction = direction;
                _tickCount = SpinCount.Scaled(data.tickCount, context);
                context.Dash(direction, distance / data.dashDuration, data.dashDuration, data.endSlowdown);
                if (!KnightFx.CanSlash)
                    context.SetSpinEffect(data.spinEffectPrefab, true, data.strikeRadius);
                ModelSpin.Begin(context.Transform, SpinCount.DegreesPerSecond(_tickCount, data.dashDuration));
                _whirl = KnightFx.Whirl(context.Transform, data.strikeRadius, _tickCount / data.dashDuration);
            }

            private int DashTickCount => _tickCount - 1;
            private float DashTickInterval => _data.dashDuration / Mathf.Max(1, DashTickCount);

            public void Tick(float elapsed)
            {
                if (_landed)
                    return;

                while (_dashTicksDone < DashTickCount && elapsed >= _dashTicksDone * DashTickInterval && _context.IsDashing)
                {
                    DamageTick();
                    _dashTicksDone++;
                }

                if (!_context.IsDashing)
                    Land();
            }

            public void OnAnimationEvent(SkillAnimationEvent animationEvent) { }

            public void End() => Land();

            private void Land()
            {
                if (_landed)
                    return;

                _landed = true;
                _context.SetSpinEffect(_data.spinEffectPrefab, false, _data.strikeRadius);
                ModelSpin.End(_context.Transform);
                if (_whirl != null)
                    _whirl.Stop();
                DamageTick();

                Vector3 landing = _context.Transform.position;
                KnightFx.CrossSlash(_context.Transform, _direction, _data.strikeRadius * 1.2f, 230f, 1.8f, 0.16f);
                KnightFx.Chips(landing);
                Burst(landing + Vector3.up);
                _context.PlayHitFeel(0.1f, 0.5f);
            }

            private void Burst(Vector3 center)
            {
                int bursts = 0;
                foreach (var target in _context.OverlapSphere(center, _data.strikeRadius))
                    if (target is Component hit && bursts++ < 2)
                        KnightFx.Burst(hit.transform.position + Vector3.up);
            }

            private void DamageTick()
            {
                _context.FlashRange(_data.strikeRadius, _data.rangeFlashDuration);
                Vector3 center = _context.Transform.position + Vector3.up;
                foreach (var target in _context.OverlapSphere(center, _data.strikeRadius))
                {
                    _context.DealDamage(target, _data.damagePerTick);
                    if (target is Component hit)
                        KnightFx.Spark(hit.transform.position + Vector3.up);
                }
            }
        }
    }
}
