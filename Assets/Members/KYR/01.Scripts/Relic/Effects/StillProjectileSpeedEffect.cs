using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "StillProjectileSpeed", menuName = "KYR/Relic/Effect/Still Projectile Speed")]
    public class StillProjectileSpeedEffect : RelicEffect
    {
        [SerializeField] private float stillDelay = 0.4f;
        [SerializeField] private float speedBonus = 0.6f;
        [SerializeField] private float moveDeadZone = 0.1f;

        private float _stillTime;
        private bool _applied;

        public override void OnEquip(RelicContext context)
        {
            _stillTime = 0f;
            Apply(false);
        }

        public override void OnUnequip(RelicContext context) => Apply(false);

        private void OnDestroy() => SkillUpgrades.Board.Clear(this);

        public override void Tick(RelicContext context, float deltaTime)
        {
            bool moving = context.Player == null || context.Player.Input.Move.sqrMagnitude > moveDeadZone * moveDeadZone;
            _stillTime = moving ? 0f : _stillTime + deltaTime;
            Apply(_stillTime >= stillDelay);
        }

        private void Apply(bool active)
        {
            if (active == _applied)
                return;

            _applied = active;
            if (active)
                SkillUpgrades.Board.Set(this, new[] { new SkillUpgradeBoard.Entry(SkillUpgradeKind.ProjectileSpeed, SkillUpgradeScope.All, speedBonus) });
            else
                SkillUpgrades.Board.Clear(this);
        }
    }
}
