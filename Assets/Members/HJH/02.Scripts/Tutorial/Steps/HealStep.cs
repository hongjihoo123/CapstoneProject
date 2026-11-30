using Assets.Members.HJH._02.Scripts.Quest;
using Members.KYR._01.Scripts.Currency;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Heal", fileName = "Step_Heal")]
    public class HealStep : TutorialStep
    {
        [SerializeField, Range(0.1f, 0.9f), Tooltip("시작할 때 남겨 둘 체력 비율")] private float startHealth = 0.5f;
        [SerializeField, Min(0), Tooltip("골드가 모자라면 이만큼 채워 줌")] private int giftGold = 100;

        [System.NonSerialized] private HealShrine _shrine;
        [System.NonSerialized] private bool _healed;

        public override bool ShouldRun(TutorialContext ctx)
        {
            _shrine = Object.FindFirstObjectByType<HealShrine>();
            return _shrine != null && ctx.Player != null;
        }

        public override void Begin(TutorialContext ctx)
        {
            _healed = false;
            HealShrine.Healed -= OnHealed;
            HealShrine.Healed += OnHealed;

            var health = ctx.Player.Health;
            health.CurrentHealth = Mathf.Min(health.CurrentHealth, health.MaxHealth * startHealth);

            CurrencyService currency = GameBootstrap.Currency;
            if (currency != null && currency.Get(CurrencyType.RunGold) < giftGold)
                currency.Add(CurrencyType.RunGold, giftGold - currency.Get(CurrencyType.RunGold));
        }

        private void OnHealed(HealShrine shrine, float amount) => _healed = true;

        public override bool IsDone(TutorialContext ctx)
        {
            ctx.View.SetGuidePoint(_shrine != null && !_shrine.PlayerNear ? _shrine.transform.position : (Vector3?)null);
            return _healed;
        }

        public override string Progress(TutorialContext ctx)
        {
            if (_shrine != null && _shrine.PlayerNear)
                return TutorialContext.Key("F") + " 골드로 체력 회복";
            return "화살표 쪽 회복 재단으로 가세요";
        }

        public override void End(TutorialContext ctx)
        {
            HealShrine.Healed -= OnHealed;
            ctx.View.SetGuidePoint(null);
        }
    }
}
