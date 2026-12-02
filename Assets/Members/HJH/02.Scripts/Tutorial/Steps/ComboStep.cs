using System.Collections.Generic;
using System.Linq;
using System.Text;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Element;
using Members.JJH._02_Scripts.ElementsSystem;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Combo", fileName = "Step_Combo")]
    public class ComboStep : TargetPracticeStep
    {
        [SerializeField, Min(1)] private int repeats = 3;
        [SerializeField, Min(0.2f)] private float refreshDelay = 1.2f;
        [SerializeField, Tooltip("가능하면 이 순서의 콤보를 시킴")] private ElementType[] preferred;

        [System.NonSerialized] private int _start;
        [System.NonSerialized] private int _seen;
        [System.NonSerialized] private float _refreshAt;
        [System.NonSerialized] private float _respawnAt;
        [System.NonSerialized] private string _comboLine;
        [System.NonSerialized] private ElementComboBook.Recipe _recipe;

        public ElementComboBook.Recipe Planned => _recipe;

        public ComboStep Prefer(int repeats, params ElementType[] sequence)
        {
            this.repeats = Mathf.Max(1, repeats);
            preferred = sequence;
            return this;
        }

        public override bool ShouldRun(TutorialContext ctx) => ctx.Hud != null && ctx.Hud.HasCombo && TryPick(ctx, preferred, out _);

        public override void Begin(TutorialContext ctx)
        {
            _seen = ctx.CombosLanded;
            _refreshAt = _respawnAt = 0f;
            _comboLine = TryPick(ctx, preferred, out _recipe) ? Describe(ctx, _recipe) : "";
            _start = Landed(ctx);
            base.Begin(ctx);
        }

        private int Landed(TutorialContext ctx) =>
            preferred != null && preferred.Length > 0 && _recipe.Sequence != null && _recipe.Sequence.SequenceEqual(preferred)
                ? ctx.CombosLandedNamed(_recipe.Name)
                : ctx.CombosLanded;

        public override bool IsDone(TutorialContext ctx)
        {
            if (Landed(ctx) - _start >= repeats)
                return true;

            RefreshAfterAttempt(ctx);
            RespawnTarget(ctx);
            return false;
        }

        private void RefreshAfterAttempt(TutorialContext ctx)
        {
            bool idle = ctx.Hud.ComboInputs.Count == 0;
            if (ctx.CombosLanded != _seen)
            {
                _seen = ctx.CombosLanded;
                _refreshAt = Time.time + refreshDelay;
            }
            else if (_refreshAt > 0f && Time.time >= _refreshAt)
            {
                ctx.RefreshCooldowns();
                _refreshAt = 0f;
            }
            else if (_refreshAt <= 0f && idle && Time.frameCount % 30 == 0)
            {
                ctx.RefreshCooldowns();
            }
        }

        private void RespawnTarget(TutorialContext ctx)
        {
            if (!TargetDown)
                _respawnAt = 0f;
            else if (_respawnAt <= 0f)
                _respawnAt = Time.time + 1f;
            else if (Time.time >= _respawnAt)
            {
                SpawnPracticeTarget(ctx);
                _respawnAt = 0f;
            }
        }

        public override string Progress(TutorialContext ctx) =>
            $"{Mathf.Clamp(Landed(ctx) - _start, 0, repeats)} / {repeats}";

        public override string GoalText(TutorialContext ctx) => _comboLine;

        private static bool TryPick(TutorialContext ctx, ElementType[] preferred, out ElementComboBook.Recipe best)
        {
            best = default;
            int bestScore = int.MaxValue;
            IReadOnlyList<ElementComboBook.Recipe> list = ctx.Hud != null ? ctx.Hud.ComboList : null;
            if (list == null)
                return false;

            float window = ctx.Hud.ComboWindow > 0f ? ctx.Hud.ComboWindow : 3f;
            foreach (ElementComboBook.Recipe recipe in list)
            {
                if (recipe.Sequence == null || recipe.Length < 2)
                    continue;

                int score = recipe.Length * 10;
                bool castable = true;
                var uses = new Dictionary<ElementType, int>();
                SkillSlotId? previous = null;
                foreach (ElementType element in recipe.Sequence)
                {
                    if (!ctx.TryGetSlotFor(element, out var slot))
                    {
                        castable = false;
                        break;
                    }

                    uses[element] = (uses.TryGetValue(element, out int n) ? n : 0) + 1;
                    int capacity = 0;
                    bool quick = false;
                    foreach (SkillSlotId other in SkillSlots.All)
                    {
                        if (!ctx.HasSkill(other) || !ctx.TryGetSlotFor(element, out var first))
                            continue;
                        var otherInfo = ctx.Hud.GetSlot(other);
                        if (!SlotHolds(ctx, other, element))
                            continue;
                        capacity += Mathf.Max(1, otherInfo.MaxCharges);
                        quick |= otherInfo.CooldownDuration < window * 0.8f;
                    }
                    if (uses[element] > capacity && !quick)
                    {
                        castable = false;
                        break;
                    }

                    if (slot == SkillSlotId.Ultimate)
                        score += 100;
                    if (previous == slot)
                        score += 5;
                    previous = slot;
                }

                if (castable && preferred != null && preferred.Length == recipe.Length && recipe.Sequence.SequenceEqual(preferred))
                    score = int.MinValue / 2;

                if (castable && score < bestScore)
                {
                    best = recipe;
                    bestScore = score;
                }
            }
            return bestScore < int.MaxValue;
        }

        private static bool SlotHolds(TutorialContext ctx, SkillSlotId slot, ElementType element)
        {
            SkillData skill = ctx.Player.SkillFsm.GetSkill(slot);
            return skill != null && skill.TryGetElement(out ElementType e) && e == element;
        }

        private static string Describe(TutorialContext ctx, ElementComboBook.Recipe recipe)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < recipe.Length; i++)
            {
                if (i > 0)
                    sb.Append("  ›  ");
                ElementType element = recipe.Sequence[i];
                sb.Append(ElementComboBook.KoreanName(element)).Append(' ')
                  .Append(TutorialContext.Key(TutorialContext.PrettyKey(ctx.Hud.KeyFor(element))));
            }
            return sb.ToString();
        }
    }
}
