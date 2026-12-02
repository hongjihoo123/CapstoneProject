using System.Linq;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.ElementsSystem;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Combo Bind", fileName = "Step_ComboBind")]
    public class ComboBindStep : TutorialStep
    {
        [SerializeField, Tooltip("이 순서로 만들게 함. 비우면 아무 콤보나 저장하면 끝")]
        private ElementType[] recommended = { ElementType.Earth, ElementType.Electric, ElementType.Electric, ElementType.Fire };

        [System.NonSerialized] private ComboBindStation _station;
        [System.NonSerialized] private int _boundAtStart;
        [System.NonSerialized] private bool _wrong;

        public ComboBindStep SetRecommended(params ElementType[] sequence)
        {
            recommended = sequence;
            return this;
        }

        public ElementType[] Recommended => recommended;

        public override bool ShouldRun(TutorialContext ctx)
        {
            _station = Object.FindFirstObjectByType<ComboBindStation>();
            return _station != null && !HasRecommended();
        }

        public override void Begin(TutorialContext ctx)
        {
            _boundAtStart = ComboLoadout.Bounds.Count;
            _wrong = false;
            _station.ResetUsed();
            AvoidStarterOverlap();
        }

        private void AvoidStarterOverlap()
        {
            var starter = ComboLoadout.Starter;
            if (starter == null || recommended == null || !ComboLoadout.Contains(recommended, starter))
                return;

            var flipped = starter.Reverse().ToArray();
            if (!ComboLoadout.Contains(recommended, flipped))
                ComboLoadout.ChooseStarter(flipped);
        }

        public override string GoalText(TutorialContext ctx) =>
            recommended != null && recommended.Length > 0 ? "추천 콤보  " + ComboLoadout.NameOf(recommended) : ctx.Format("콤보 만들기");

        public override bool IsDone(TutorialContext ctx)
        {
            bool open = ComboBindPanel.IsOpen;
            ctx.View.SetGuidePoint(_station != null && !open ? _station.transform.position : (Vector3?)null);
            if (open || ComboLoadout.Bounds.Count <= _boundAtStart)
                return false;

            if (recommended == null || recommended.Length == 0 || HasRecommended())
                return true;

            ComboLoadout.Unbind(ComboLoadout.Bounds.Count - 1);
            _station.ResetUsed();
            _wrong = true;
            return false;
        }

        private bool HasRecommended() =>
            recommended != null && recommended.Length > 0 && ComboLoadout.Bounds.Any(bound => bound.SequenceEqual(recommended));

        public override string Progress(TutorialContext ctx)
        {
            string wrong = _wrong ? "<color=#FF9A8A>추천 콤보와 다릅니다. 다시</color>  " : "";
            if (ComboBindPanel.IsOpen)
                return wrong + "추천 순서대로 채우고 " + TutorialContext.Key("저장하기");
            if (_station != null && _station.PlayerNear)
                return wrong + TutorialContext.Key("F") + " 콤보 바인딩";
            return wrong + "콤보 상점으로 가세요";
        }

        public override void End(TutorialContext ctx) => ctx.View.SetGuidePoint(null);
    }
}
