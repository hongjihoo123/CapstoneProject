using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Gunner
{
    [CreateAssetMenu(menuName = "Skill/Gunner/Shock Cannon")]
    public class ShockCannonSkillData : SkillData
    {
        [Header("Energy barrel (charge)")]
        [SerializeField] private float chargeTime = 0.3f;
        [SerializeField] private float barrelLength = 2.2f;
        [SerializeField] private float barrelWidth = 0.7f;

        [Header("Shell")]
        [SerializeField] private float shellSpeed = 35f;
        [SerializeField] private float shellRange = 22f;
        [SerializeField] private float shellRadius = 0.5f;
        [SerializeField] private float shellDamage = 120f;

        [Header("Shrapnel")]
        [SerializeField, Min(1)] private int shrapnelCount = 10;
        [SerializeField] private float shrapnelSpeed = 18f;
        [SerializeField] private float shrapnelRange = 7f;
        [SerializeField] private float shrapnelRadius = 0.35f;
        [SerializeField] private float shrapnelDamage = 30f;
        [SerializeField, Tooltip("파편이 적한테 맞으면 그 자리에서 작게 한 번 더 터짐")] private float shrapnelBlastRadius = 1.6f;
        [SerializeField] private float shrapnelBlastDamage = 15f;

        [Header("Recoil step")]
        [SerializeField] private float recoilDistance = 2.5f;
        [SerializeField] private float recoilDuration = 0.15f;

        [Header("Feel")]
        [SerializeField] private float hitStop = 0.12f;
        [SerializeField] private float shake = 0.55f;
        [SerializeField, Tooltip("Rumble while the barrel charges, grows to this.")] private float chargeRumble = 0.16f;
        [SerializeField, Tooltip("Shake when the shell leaves the barrel.")] private float fireShake = 0.5f;
        [SerializeField] private float fireShakeDuration = 0.32f;
        [SerializeField, Tooltip("Camera pushed opposite the shot (world units).")] private float cameraKick = 0.9f;
        [SerializeField, Tooltip("Shake when the shell bursts without hitting anyone.")] private float missShake = 0.3f;

        protected override Color DefaultFxColor => new(1f, 0.55f, 0.15f);

        public override ISkillExecution Begin(ISkillContext context) => new Execution(this, context);

        private sealed class Execution : ISkillExecution
        {
            private readonly ShockCannonSkillData _data;
            private readonly ISkillContext _context;
            private readonly Vector3 _direction;
            private FxHandle _barrel;
            private GunnerFx.CannonCharge _charge;
            private bool _fired;

            public Execution(ShockCannonSkillData data, ISkillContext context)
            {
                _data = data;
                _context = context;
                _direction = context.AimDirection;

                (Vector3 start, Vector3 tip) = Barrel();
                _barrel = Fx.EnergyCannon(start, tip, data.FxColor, data.barrelWidth);
                _charge = GunnerFx.CannonChargeStart(context.Transform.position, tip, data.FxColor);
            }

            public void Tick(float elapsed)
            {
                if (_fired)
                    return;

                (Vector3 start, Vector3 tip) = Barrel();
                if (elapsed < _data.chargeTime)
                {
                    float charge = elapsed / _data.chargeTime;
                    _barrel.SetPoints(start, tip);
                    _barrel.SetValue(Mathf.Lerp(0.35f, 1f, charge));
                    _context.PlayShake(_data.chargeRumble * charge * charge, 0.06f);
                    GunnerFx.CannonCharging(_charge, _context.Transform.position, tip, _data.FxColor, charge);
                    return;
                }

                Fire(tip);
            }

            public void OnAnimationEvent(SkillAnimationEvent animationEvent) { }

            public void End()
            {
                _barrel?.Kill();
                _charge?.Kill();
            }

            private (Vector3 start, Vector3 tip) Barrel()
            {
                Vector3 start = SkillMuzzle.Of(_context);
                GroundTrace.Trace(_context, start, _direction, _data.barrelLength, _path);
                return (start, _path[_path.Count - 1]);
            }

            private readonly System.Collections.Generic.List<Vector3> _path = new();

            private void Fire(Vector3 tip)
            {
                _fired = true;
                _barrel.Kill();
                _barrel = null;
                _charge?.Kill();
                _charge = null;

                Color color = _data.FxColor;
                Vector3 flight = SkillMuzzle.Flight(_context, tip, out float lift);
                var settings = new SkillProjectile.Settings
                {
                    Skill = _data,
                    VisualLift = lift,
                    Speed = _data.shellSpeed,
                    MaxDistance = _data.shellRange,
                    Radius = _data.shellRadius,
                    Color = GunnerFx.Hot(color, 0.45f),
                    TravelPrefab = GunnerFx.ShellPrefab,
                    TravelColor = Color.white,
                    VisualSize = 1.4f,
                    Style = FxLibrary.Gunner
                };

                Vector3 direction = _direction;
                ISkillContext context = _context;
                ShockCannonSkillData data = _data;
                context.Run(new SkillProjectile(context, flight, direction, settings,
                    (target, point) => data.OnShellHit(context, target, point),
                    point =>
                    {
                        GunnerFx.CannonExplode(point - Vector3.up, color);
                        context.PlayShake(data.missShake, 0.25f);
                    }));

                GunnerFx.CannonFire(tip, context.Transform.position, direction, color);

                context.Dash(-direction, data.recoilDistance / data.recoilDuration, data.recoilDuration, 0f, faceDirection: false);
                context.PlayHitFeel(0.04f, 0f);
                context.PlayShake(data.fireShake, data.fireShakeDuration);
                context.PlayCameraKick(-direction * data.cameraKick, 0.3f);
            }
        }

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 start = context.Transform.position;
            float reach = shellRange * SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileRange, this);
            float width = shellRadius * 2f * SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileSize, this);
            preview.Path(start, start + context.AimDirection * reach, width);
        }

        private void OnShellHit(ISkillContext context, IDamageable target, Vector3 point)
        {
            Color color = FxColor;
            context.DealDamage(target, shellDamage, this);
            context.PlayHitFeel(hitStop, shake);
            context.PlayCameraKick(Vector3.down * 0.5f, 0.25f);

            Vector3 ground = point - Vector3.up;
            GunnerFx.CannonExplode(ground, color);
            AttackAreaBus.Raise(AttackArea.Circle(AttackAreaKind.Skill, point, 1.5f, 0.2f));

            var settings = new SkillProjectile.Settings
            {
                Skill = this,
                Speed = shrapnelSpeed,
                MaxDistance = shrapnelRange,
                Radius = shrapnelRadius,
                Ignore = target,
                Color = Color.Lerp(color, Color.white, 0.3f),
                TravelPrefab = GunnerFx.ShardPrefab,
                TravelColor = Color.white,
                VisualSize = 0.25f,
                Style = FxLibrary.Gunner
            };

            int count = shrapnelCount + Mathf.RoundToInt(SkillUpgrades.Exact(SkillUpgradeKind.ShrapnelCount, SkillUpgradeScope.Ultimate));
            bool dense = SkillUpgrades.Exact(SkillUpgradeKind.ShrapnelDense, SkillUpgradeScope.Ultimate) > 0f;
            float shrapnelHit = dense ? shrapnelDamage * 0.65f : shrapnelDamage;
            if (dense)
                count *= 2;
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, 360f * i / count, 0f) * Vector3.forward;
                context.Run(new SkillProjectile(context, point, direction, settings,
                    (hit, hitPoint) =>
                    {
                        context.DealDamage(hit, shrapnelHit, this);
                        using (GunnerFx.Style())
                            SkillBlast.Explode(context, hitPoint, shrapnelBlastRadius, shrapnelBlastDamage, color, 0.02f, 0.15f, 0.8f);
                        SodFire.Blast(hitPoint - Vector3.up * 0.4f, 0.4f);
                    }));
            }
        }
    }
}
