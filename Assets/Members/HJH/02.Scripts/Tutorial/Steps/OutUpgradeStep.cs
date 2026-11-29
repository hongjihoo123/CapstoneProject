using Assets.Members.HJH._02.Scripts.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Out Upgrade", fileName = "Step_OutUpgrade")]
    public class OutUpgradeStep : TutorialStep
    {
        public enum UpgradeTask { Open, Learn, Close }

        [SerializeField] private UpgradeTask task = UpgradeTask.Open;
        [SerializeField, Min(1), Tooltip("Learn 단계에서 배워야 하는 추천 랭크 수")] private int ranksToLearn = 3;

        [System.NonSerialized] private int _start;

        public UpgradeTask Task => task;

        public OutUpgradeStep Set(UpgradeTask task)
        {
            this.task = task;
            return this;
        }

        public override bool ShouldRun(TutorialContext ctx) =>
            ctx.Pick != null && (task == UpgradeTask.Open || SkillTreeScreen.IsOpen);

        public override void Begin(TutorialContext ctx)
        {
            if (task == UpgradeTask.Open)
                ctx.Pick.SelectUpgradableCharacter();
            else
                ctx.View.SetBanner(true);

            _start = Learned();
        }

        public override bool IsResumeInput(TutorialContext ctx) => true;

        public override bool IsDone(TutorialContext ctx)
        {
            switch (task)
            {
                case UpgradeTask.Open:
                    return SkillTreeScreen.IsOpen;
                case UpgradeTask.Close:
                    return !SkillTreeScreen.IsOpen;
            }

            SkillTreeScreen screen = SkillTreeScreen.Current;
            ctx.View.SetBanner(screen != null);
            if (screen == null)
            {
                ctx.TryGetAnchor(TutorialAnchorIds.PickOutUpgrade, out RectTransform button);
                ctx.View.SetAnchor(button);
                return false;
            }

            ctx.View.SetAnchor(screen.IsNextSelected ? screen.LearnAnchor : screen.RouteAnchor);
            return Learned() - _start >= ranksToLearn || !CanLearnMore();
        }

        public override string Progress(TutorialContext ctx)
        {
            if (task != UpgradeTask.Learn)
                return null;
            if (!SkillTreeScreen.IsOpen)
                return "아웃 업그레이드를 다시 여세요";
            return $"배움 {Mathf.Clamp(Learned() - _start, 0, ranksToLearn)} / {ranksToLearn}";
        }

        public override void End(TutorialContext ctx)
        {
            if (task == UpgradeTask.Close || !SkillTreeScreen.IsOpen)
                ctx.View.SetBanner(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private static int Learned()
        {
            SkillTreeScreen screen = SkillTreeScreen.Current;
            if (screen == null || screen.Route == null)
                return 0;

            screen.Route.Count(out int done, out _);
            return done;
        }

        private static bool CanLearnMore()
        {
            SkillTreeScreen screen = SkillTreeScreen.Current;
            if (screen == null || screen.Route == null || !screen.Route.TryGetNext(out var next))
                return false;

            return Element.Upgrade.SkillTreeProgress.CanLearn(screen.Tree, screen.Tree.FindNode(next.nodeId))
                   == global::Members.KYR._01.Scripts.Enchant.EnchantLearnResult.Ok;
        }
    }
}
