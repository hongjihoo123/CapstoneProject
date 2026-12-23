using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill
{
    [CreateAssetMenu(menuName = "Skill/Element/Projectile (투사체)")]
    public class ProjectileSkill : ElementSkillBase
    {
        [Header("투사체")]
        [SerializeField] private float range = 9f;
        [SerializeField] private float speed = 18f;
        [SerializeField, Tooltip("투사체 굵기(반지름)")] private float radius = 0.4f;
        [SerializeField, Min(1), Tooltip("여러 개면 부채꼴로 퍼짐. 적 하나는 한 번만 맞음")] private int count = 1;
        [SerializeField, Tooltip("여러 개일 때 퍼지는 각도")] private float spread = 40f;
        [SerializeField, Tooltip("뚫고 지나감")] private bool pierce;
        [SerializeField, Tooltip("0 = 맞은 적만, 아니면 맞은 자리에서 이 범위로 터짐")] private float explodeRadius;
        [SerializeField, Tooltip("날아가는 이펙트. 비우면 원소 색 구슬")] private FxSlot travelFx = new();
        [SerializeField, Tooltip("켜면 밀치기가 날아가는 방향 말고 옆으로 (회오리)")] private bool pushSideways;

        private const float ExtraShotAngle = 12f;

        private int ShotCount => SkillUpgrades.ProjectileCount(count, this);
        private float ShotRange => range * SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileRange, this);
        private float ShotRadius => radius * SkillUpgrades.ProjectileMultiplier(SkillUpgradeKind.ProjectileSize, this);

        protected override ISkillExecution Cast(ElementSkillCast cast)
        {
            int shots = ShotCount;
            Vector3 aim = cast.Aim(ShotRange, out _);
            Vector3 origin = cast.Muzzle;
            cast.PlayCast(aim);
            cast.Recoil(aim, 0.08f + 0.02f * shots);
            cast.Context.PlayShake(0.06f, 0.08f);

            for (int i = 0; i < shots; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, ShotAngle(i), 0f) * aim;
                Launch(cast, origin, direction);
            }
            return null;
        }

        private float ShotAngle(int index)
        {
            if (index < count)
                return count > 1 ? Mathf.Lerp(-spread * 0.5f, spread * 0.5f, index / (count - 1f)) : 0f;

            int extra = index - count;
            float side = extra % 2 == 0 ? 1f : -1f;
            float edge = count > 1 ? spread * 0.5f : 0f;
            float step = count > 1 ? spread / (count - 1f) : ExtraShotAngle;
            return side * (edge + step * (extra / 2 + 1));
        }

        private float PreviewSpread(int shots)
        {
            float widest = 0f;
            for (int i = 0; i < shots; i++)
                widest = Mathf.Max(widest, Mathf.Abs(ShotAngle(i)));
            return Mathf.Min(360f, widest * 2f);
        }

        private void Launch(ElementSkillCast cast, Vector3 origin, Vector3 direction)
        {
            origin = SkillMuzzle.Flight(cast.Context, origin, out float lift);
            float hitRadius = ShotRadius;
            var settings = new SkillProjectile.Settings
            {
                Skill = this,
                VisualLift = lift,
                Speed = speed,
                MaxDistance = range,
                Radius = radius,
                Pierce = pierce,
                Color = cast.Color,
                VisualSize = Mathf.Max(0.3f, radius * 1.4f),
                TravelPrefab = travelFx.prefab,
                TravelColor = cast.TintOf(travelFx)
            };

            cast.Context.Run(new SkillProjectile(cast.Context, origin, direction, settings, OnHit, OnFinish));

            void OnHit(RobotWeapons.IDamageable target, Vector3 point)
            {
                if (explodeRadius <= 0f && cast.Hit(target, PushOf(target, point, direction)))
                    cast.Feel(1);
            }

            void OnFinish(Vector3 point)
            {
                if (explodeRadius > 0f)
                    cast.Impact(point, explodeRadius);
                else
                    CombatFeedback.SurfaceImpact(point, direction, Mathf.Max(0.8f, hitRadius * 1.5f));
            }
        }

        private Vector3 PushOf(RobotWeapons.IDamageable target, Vector3 point, Vector3 direction)
        {
            if (!pushSideways)
                return direction;
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 offset = ElementSkillCast.PositionOf(target, point) - point;
            return Vector3.Dot(offset, side) < 0f ? -side : side;
        }

        public override void DescribePreview(ISkillContext context, ISkillPreview preview)
        {
            Vector3 start = context.Transform.position;
            int shots = ShotCount;
            float reach = ShotRange;
            Vector3 direction = SkillAim.Resolve(context, 0f, reach, out _);
            if (shots > 1)
                preview.Cone(start, direction, reach, PreviewSpread(shots));
            else
                preview.Path(start, start + direction * reach, ShotRadius * 2f);
            preview.DirectionLine(start, start + direction * reach);
        }

        protected override void DescribeShape(List<SkillStat> stats)
        {
            stats.Add(new SkillStat("사거리", $"{range:0.#}m"));
            if (count > 1)
                stats.Add(new SkillStat("개수", $"{count}개 (적 하나당 한 번)"));
            if (pierce)
                stats.Add(new SkillStat("관통", "O"));
            if (explodeRadius > 0f)
                stats.Add(new SkillStat("폭발 범위", $"{explodeRadius:0.#}m"));
        }
    }
}
