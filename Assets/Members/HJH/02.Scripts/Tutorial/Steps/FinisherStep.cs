using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    [CreateAssetMenu(menuName = "HJH/Tutorial/Step - Finisher", fileName = "Step_Finisher")]
    public class FinisherStep : TargetPracticeStep
    {
        [SerializeField, Min(0.2f)] private float refreshDelay = 1f;

        [System.NonSerialized] private TutorialContext _ctx;
        [System.NonSerialized] private bool _released;
        [System.NonSerialized] private bool _expired;
        [System.NonSerialized] private float _refreshAt;
        [System.NonSerialized] private float _respawnAt;

        public override bool ShouldRun(TutorialContext ctx) =>
            ctx.Hud != null && (ctx.Hud.FinisherReady || ctx.Hud.ComboStock.Count > 0);

        public override void Begin(TutorialContext ctx)
        {
            _ctx = ctx;
            _released = _expired = false;
            _refreshAt = _respawnAt = 0f;
            ctx.Hud.FinisherArmed += OnArmed;
            ctx.Hud.FinisherExpired += OnExpired;
            ctx.Hud.FinisherReleased += OnReleased;
            base.Begin(ctx);
        }

        private void OnArmed(int stacks, float scale)
        {
            _expired = false;
            _ctx.RefreshCooldowns();
        }

        private void OnExpired() => _expired = true;

        private void OnReleased(SkillSlotId slot, float scale) => _released = true;

        public override bool IsDone(TutorialContext ctx)
        {
            if (_released && TargetDown)
                return true;

            if (!_released)
                KeepSkillsReady(ctx);
            RespawnTarget(ctx);
            return false;
        }

        private void KeepSkillsReady(TutorialContext ctx)
        {
            bool idle = ctx.Hud.ComboInputs.Count == 0 && !ctx.Hud.FinisherReady;
            if (idle && Time.time >= _refreshAt)
            {
                ctx.RefreshCooldowns();
                _refreshAt = Time.time + refreshDelay;
            }
        }

        private void RespawnTarget(TutorialContext ctx)
        {
            if (_released || !TargetDown)
            {
                _respawnAt = 0f;
                return;
            }

            if (_respawnAt <= 0f)
                _respawnAt = Time.time + 1f;
            else if (Time.time >= _respawnAt)
            {
                SpawnPracticeTarget(ctx);
                _respawnAt = 0f;
            }
        }

        public override string GoalText(TutorialContext ctx) =>
            ctx.Format("콤보 뒤 {Finisher} 로 피니시 준비, 스킬 사용");

        public override string Progress(TutorialContext ctx)
        {
            if (_released)
                return "더미 부수기";
            if (ctx.Hud.FinisherReady)
                return $"{ctx.Hud.FinisherTimeLeft:0.0}초 안에 스킬 사용";
            if (ctx.Hud.ComboStock.Count > 0)
                return ctx.Format("{Finisher} 눌러서 피니시 준비");
            return _expired ? "<color=#FF9A8A>시간 초과</color> 콤보를 다시 성공시키세요" : "콤보를 다시 성공시키세요";
        }

        public override void End(TutorialContext ctx)
        {
            if (ctx.Hud != null)
            {
                ctx.Hud.FinisherArmed -= OnArmed;
                ctx.Hud.FinisherExpired -= OnExpired;
                ctx.Hud.FinisherReleased -= OnReleased;
            }
            base.End(ctx);
        }
    }
}
