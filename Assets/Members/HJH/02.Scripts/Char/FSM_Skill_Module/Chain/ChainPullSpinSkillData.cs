using Assets.Members.HJH._02.Scripts.Char.Visual;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Chain
{
    [CreateAssetMenu(menuName = "Skill/Chain/Chain Pull Spin")]
    public class ChainPullSpinSkillData : SkillData
    {
        [SerializeField] private float maxRange = 8f;
        [SerializeField] private float minRange = 2f;
        [SerializeField] private float riseHeight = 6f;
        [SerializeField] private float riseDuration = 0.35f;
        [SerializeField] private float diveDuration = 0.3f;
        [SerializeField] private float spinDuration = 2.5f;
        [SerializeField] private float spinTickInterval = 0.25f;
        [SerializeField] private float spinRadius = 3.2f;
        [SerializeField] private float spinDamagePerTick = 15f;
        [SerializeField] private float landingStun = 1f;
        [SerializeField, Tooltip("Enemies closer than this are pushed out on landing so the player never ends up inside one.")]
        private float landingPushRadius = 1.2f;
        [SerializeField] private GameObject spinEffectPrefab;

        public System.Action<bool> SecondLeap { get; set; }
        public float SecondLeapDuration => riseDuration + diveDuration;

        protected override Color DefaultFxColor => DefaultFlame;

        private static readonly Color DefaultFlame = new(1f, 0.5f, 0.2f);

        public override float CancelStartTime => riseDuration + diveDuration + CancelDelay;

        public override ISkillExecution Begin(ISkillContext context) => new Execution(this, context);

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 direction = SkillAim.Resolve(context, minRange, maxRange, out float distance);

            Vector3 start = context.Transform.position;
            Vector3 destination = start + direction * distance;

            preview.RangeCircle(start, maxRange);
            preview.DirectionLine(start, start + direction * maxRange);
            preview.Path(start, destination, 0.6f);
            preview.Circle(destination, spinRadius);
        }

        private sealed class Execution : ISkillExecution
        {
            private enum Phase { Rise, Dive, Drop, Landed }

            private readonly ChainPullSpinSkillData _data;
            private readonly ISkillContext _context;
            private readonly Vector3 _origin;
            private Phase _phase = Phase.Rise;
            private Vector3 _diveStart;
            private Vector3 _destination;
            private Vector3 _dropStart;
            private Vector3 _dropEnd;
            private float _dropStartTime;
            private bool _spinning;
            private float _nextTick;
            private readonly float _tickInterval;
            private FxWhirl _whirl;
            private float _leapStart = -1f;
            private Vector3 _leapFrom;
            private Vector3 _leapTo;

            public Execution(ChainPullSpinSkillData data, ISkillContext context)
            {
                _data = data;
                _context = context;
                _origin = context.Transform.position;

                Vector3 direction = SkillAim.Resolve(context, data.minRange, data.maxRange, out float distance);
                Vector3 flat = _origin + direction * distance;
                _destination = context.TryFindGround(flat + Vector3.up * data.riseHeight, out Vector3 ground) ? ground : flat;
                _nextTick = LandTime;
                _tickInterval = Mathf.Max(0.05f, data.spinTickInterval) / SpinCount.Speed(context);
            }

            private float LandTime => _data.riseDuration + _data.diveDuration;

            public void Tick(float elapsed)
            {
                if (_leapStart >= 0f)
                {
                    FlyAgain(elapsed - _leapStart);
                    return;
                }

                if (_phase != Phase.Landed)
                {
                    if (elapsed >= LandTime)
                        Land();
                    else
                        Fly(elapsed);
                }

                UpdateSpin(elapsed, LandTime);
            }

            public void OnAnimationEvent(SkillAnimationEvent animationEvent) { }

            public void End()
            {
                StopSpin();
                if (_leapStart >= 0f)
                    LandAgain(_leapTo);
                _context.CancelDash();
            }

            private void Fly(float elapsed)
            {
                Vector3 current = _context.Transform.position;

                if (_phase == Phase.Drop)
                {
                    float t = Mathf.InverseLerp(_dropStartTime, LandTime, elapsed);
                    _context.SetScriptedPosition(Vector3.Lerp(_dropStart, _dropEnd, t * t));
                    return;
                }

                Vector3 target = elapsed < _data.riseDuration
                    ? RisePoint(elapsed / _data.riseDuration)
                    : DivePoint((elapsed - _data.riseDuration) / _data.diveDuration);

                if (_context.SweepEnvironment(current, target))
                {
                    BeginDrop(current, elapsed);
                    target = current;
                }

                _context.SetScriptedPosition(target);
            }

            private Vector3 RisePoint(float t)
            {
                float eased = 1f - (1f - t) * (1f - t);
                return _origin + Vector3.up * (_data.riseHeight * eased);
            }

            private Vector3 DivePoint(float t)
            {
                if (_phase != Phase.Dive)
                {
                    _phase = Phase.Dive;
                    _diveStart = _context.Transform.position;
                }

                return Vector3.Lerp(_diveStart, _destination, t * t);
            }

            private void BeginDrop(Vector3 from, float elapsed)
            {
                _phase = Phase.Drop;
                _dropStart = from;
                _dropStartTime = elapsed;
                _context.TryFindGround(from, out _dropEnd);
            }

            private void Land()
            {
                Vector3 landing = _phase switch
                {
                    Phase.Drop => _dropEnd,
                    Phase.Dive => _destination,
                    _ => _context.TryFindGround(_context.Transform.position, out Vector3 ground) ? ground : _origin
                };

                _phase = Phase.Landed;
                _context.SetScriptedPosition(landing);
                _context.CancelDash();
                _context.PushAway(landing, _data.landingPushRadius);
                int bursts = 0;
                foreach (var target in _context.OverlapSphere(landing + Vector3.up, _data.spinRadius))
                {
                    RobotWeapons.CrowdControl.Of(target)?.ApplyStun(_data.landingStun);
                    if (target is Component hit && bursts++ < 3)
                        KnightFx.Burst(hit.transform.position + Vector3.up);
                }

                Vector3 forward = _destination - _origin;
                KnightFx.CrossSlash(_context.Transform, forward, _data.spinRadius * 1.3f, 270f, 2.2f, 0.2f);
                KnightFx.Chips(landing);
                Fx.Shockwave(landing + Vector3.up * 0.1f, DefaultFlame, _data.spinRadius);
                HitFeel.Zoom(0.035f, 0.3f);
                _context.PlayHitFeel(0.14f, 0.7f);
            }

            private void UpdateSpin(float elapsed, float spinStart)
            {
                float spinEnd = spinStart + _data.spinDuration;

                if (!_spinning && elapsed >= spinStart && elapsed <= spinEnd)
                {
                    _spinning = true;
                    _context.FlashRange(_data.spinRadius, 0.25f);
                    if (!KnightFx.CanSlash)
                        _context.SetSpinEffect(_data.spinEffectPrefab, true, _data.spinRadius);
                    ModelSpin.Begin(_context.Transform, SpinCount.DegreesPerSecond(1, _tickInterval));
                    _whirl = KnightFx.Whirl(_context.Transform, _data.spinRadius, 1f / _tickInterval);
                }
                else if (_spinning && elapsed > spinEnd)
                {
                    StopSpin();
                    FinalSweep();
                    if (_data.SecondLeap != null)
                        LeapAgain(elapsed);
                }

                while (elapsed >= _nextTick && _nextTick <= spinEnd)
                {
                    SpinTick();
                    _nextTick += _tickInterval;
                }
            }

            private void LeapAgain(float elapsed)
            {
                _leapStart = elapsed;
                _leapFrom = _context.Transform.position;
                Vector3 flat = _leapFrom + SkillAim.Resolve(_context, _data.minRange, _data.maxRange, out float distance) * distance;
                _leapTo = _context.TryFindGround(flat + Vector3.up * _data.riseHeight, out Vector3 ground) ? ground : flat;
                KnightFx.Chips(_leapFrom);
                Fx.Shockwave(_leapFrom + Vector3.up * 0.1f, DefaultFlame, 2f);
                _data.SecondLeap?.Invoke(false);
            }

            private void FlyAgain(float time)
            {
                if (time >= _data.SecondLeapDuration)
                {
                    LandAgain(_leapTo);
                    return;
                }

                Vector3 apex = _leapFrom + Vector3.up * _data.riseHeight;
                float up = Mathf.Clamp01(time / _data.riseDuration);
                float down = Mathf.Clamp01((time - _data.riseDuration) / _data.diveDuration);
                Vector3 target = time < _data.riseDuration
                    ? Vector3.Lerp(_leapFrom, apex, 1f - (1f - up) * (1f - up))
                    : Vector3.Lerp(apex, _leapTo, down * down);

                Vector3 current = _context.Transform.position;
                if (_context.SweepEnvironment(current, target))
                {
                    LandAgain(_context.TryFindGround(current, out Vector3 ground) ? ground : _leapFrom);
                    return;
                }

                _context.SetScriptedPosition(target);
            }

            private void LandAgain(Vector3 landing)
            {
                _leapStart = -1f;
                _context.SetScriptedPosition(landing);
                _context.CancelDash();
                _context.PushAway(landing, _data.landingPushRadius);
                KnightFx.CrossSlash(_context.Transform, landing - _leapFrom, _data.spinRadius * 1.5f, 270f, 2.6f, 0.22f);
                KnightFx.Chips(landing);
                Fx.Shockwave(landing + Vector3.up * 0.1f, DefaultFlame, _data.spinRadius * 1.3f);
                HitFeel.Zoom(0.035f, 0.3f);
                _context.PlayHitFeel(0.14f, 0.8f);
                _data.SecondLeap?.Invoke(true);
            }

            private void FinalSweep()
            {
                Vector3 feet = _context.Transform.position;
                KnightFx.Slash(new CrescentShape
                {
                    Follow = _context.Transform, Forward = _destination - _origin, Radius = _data.spinRadius * 1.2f, Arc = 360f,
                    Width = 2.4f, Height = 0.9f, Duration = 0.2f, Clockwise = true
                });
                KnightFx.Chips(feet);
                Fx.Shockwave(feet + Vector3.up * 0.1f, DefaultFlame, _data.spinRadius);
                _context.PlayHitFeel(0.08f, 0.5f);
            }

            private void StopSpin()
            {
                if (!_spinning)
                    return;

                _spinning = false;
                if (_whirl != null)
                    _whirl.Stop();
                _context.SetSpinEffect(_data.spinEffectPrefab, false, _data.spinRadius);
                ModelSpin.End(_context.Transform);
            }

            private void SpinTick()
            {
                int sparks = 0;
                Vector3 center = _context.Transform.position + Vector3.up;
                foreach (var target in _context.OverlapSphere(center, _data.spinRadius))
                {
                    _context.DealDamage(target, _data.spinDamagePerTick);
                    if (target is Component hit && sparks++ < 3)
                        KnightFx.Spark(hit.transform.position + Vector3.up);
                }
            }
        }
    }
}
