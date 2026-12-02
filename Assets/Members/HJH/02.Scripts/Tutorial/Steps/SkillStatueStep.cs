using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.SkillSwap;
using Members.JJH._02_Scripts.ElementsSystem;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Skill Statue", fileName = "Step_SkillStatue")]
    public class SkillStatueStep : TutorialStep
    {
        [SerializeField] private ElementType[] required = { ElementType.Electric, ElementType.Earth };

        public override bool ShouldRun(TutorialContext ctx) => SkillPickup.All.Count > 0 && !Done(ctx);

        public override string GoalText(TutorialContext ctx)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (ElementType element in required)
                names.Add(ElementComboBook.KoreanName(element));
            return ctx.Format("스킬 석상 " + string.Join("·", names) + " {F}");
        }

        public override bool IsDone(TutorialContext ctx)
        {
            ctx.View.SetGuidePoint(NextStatue(ctx));
            return Done(ctx);
        }

        private bool Done(TutorialContext ctx)
        {
            foreach (ElementType element in required)
                if (!Owns(ctx, element))
                    return false;
            return true;
        }

        private static bool Owns(TutorialContext ctx, ElementType element)
        {
            if (ctx.Player == null || ctx.Player.SkillFsm == null)
                return false;

            foreach (SkillSlotId slot in SkillSlots.All)
            {
                if (!SkillSlots.IsSwappable(slot))
                    continue;
                SkillData skill = ctx.Player.SkillFsm.GetSkill(slot);
                if (skill != null && skill.TryGetElement(out ElementType owned) && owned == element)
                    return true;
            }
            return false;
        }

        private Vector3? NextStatue(TutorialContext ctx)
        {
            Vector3 me = ctx.Player != null ? ctx.Player.transform.position : Vector3.zero;
            Vector3? best = null;
            float bestSqr = float.MaxValue;
            foreach (SkillPickup pickup in SkillPickup.All)
            {
                if (pickup == null || pickup.Skill == null || !pickup.gameObject.activeInHierarchy)
                    continue;
                if (!pickup.Skill.TryGetElement(out ElementType element) || System.Array.IndexOf(required, element) < 0 || Owns(ctx, element))
                    continue;

                float sqr = (pickup.transform.position - me).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = pickup.transform.position;
                }
            }
            return best;
        }

        public override string Progress(TutorialContext ctx)
        {
            SkillSwapInteractor swap = Object.FindFirstObjectByType<SkillSwapInteractor>();
            if (swap != null && swap.Choosing != null)
                return $"교체할 칸 {TutorialContext.Key(ctx.KeyLabel(SkillSlotId.Basic1))} 또는 {TutorialContext.Key(ctx.KeyLabel(SkillSlotId.Basic2))}";

            int got = 0;
            foreach (ElementType element in required)
                if (Owns(ctx, element))
                    got++;
            return $"{got} / {required.Length}";
        }

        public override void End(TutorialContext ctx) => ctx.View.SetGuidePoint(null);
    }
}
