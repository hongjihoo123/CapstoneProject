using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Members.JJH._02_Scripts.ElementsSystem;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public static class TutorialDefaults
    {
        public const string ResourceFolder = "HJH/Tutorial/";
        public const string PickName = "Tutorial_Pick";
        public const string StageName = "Tutorial_Stage";
        public const string UpgradeName = "Tutorial_Upgrade";
        public const string MainMenuScene = "MainMenu";
        public const string StageScene = "Map_Training";

        public static TutorialSequence Load(string name)
        {
            var asset = Resources.Load<TutorialSequence>(ResourceFolder + name);
            if (asset != null)
                return asset;

            Debug.Log($"[Tutorial] {name} 에셋이 없어 기본 순서로 진행");
            if (name == PickName)
                return CreatePick();
            return name == UpgradeName ? CreateUpgrade() : CreateStage(null);
        }

        public static TutorialSequence CreatePick() => TutorialSequence.Create("", true,
            Pick(PickScreenStep.PickTask.Character, "캐릭터 선택", "{1~3} 또는 초상화", TutorialAnchorIds.PickPortraits),
            Pick(PickScreenStep.PickTask.Character, "스킬", "아이콘에 마우스를 올려 확인, 색이 원소", TutorialAnchorIds.PickSkills),
            Pick(PickScreenStep.PickTask.Combo, "시작 콤보", "1개 선택, 순서대로 쓰면 강화", TutorialAnchorIds.PickCombos),
            Pick(PickScreenStep.PickTask.Start, "게임 시작", "", TutorialAnchorIds.PickStart));

        public static TutorialSequence CreateUpgrade() => TutorialSequence.Create("", true,
            Upgrade(OutUpgradeStep.UpgradeTask.Open, "아웃 업그레이드", "소울로 영구 강화", TutorialAnchorIds.PickOutUpgrade),
            Upgrade(OutUpgradeStep.UpgradeTask.Learn, "소울로 영구 강화", "추천 노드 {배우기}", TutorialAnchorIds.TreeRoute));

        private static TutorialStep Pick(PickScreenStep.PickTask task, string title, string goal, string anchor) =>
            Step<PickScreenStep>().Set(task).Configure(title, "", anchor, pauseTime: false).Goal(goal);

        private static TutorialStep Upgrade(OutUpgradeStep.UpgradeTask task, string title, string goal, string anchor) =>
            Step<OutUpgradeStep>().Set(task).Configure(title, "", anchor, pauseTime: false).Goal(goal);

        public static readonly ElementType[] RecommendedCombo = { ElementType.Earth, ElementType.Electric, ElementType.Electric, ElementType.Fire };

        public static TutorialSequence CreateStage(GameObject targetPrefab)
        {
            ActionStep basic = Action(ActionStep.ActionKind.BasicAttack, SkillSlotId.Weapon, "평타", "{Fire} 더미 부수기");
            basic.SetTarget(targetPrefab);

            ActionStep weapon = Action(ActionStep.ActionKind.Skill, SkillSlotId.Weapon, "우클릭 스킬", "{Weapon} 더미 부수기");
            weapon.SetTarget(targetPrefab);

            ActionStep ultimate = Action(ActionStep.ActionKind.Skill, SkillSlotId.Ultimate, "궁극기", "{Ultimate} 더미 부수기");
            ultimate.SetTarget(targetPrefab);

            ComboStep combo = Step<ComboStep>();
            combo.Configure("콤보", "", pauseTime: false);
            combo.Prefer(1, RecommendedCombo);
            combo.SetTarget(targetPrefab);

            FinisherStep finisher = Step<FinisherStep>();
            finisher.Configure("피니시", "", pauseTime: false);
            finisher.SetTarget(targetPrefab);

            TargetWaveStep wave = Step<TargetWaveStep>();
            wave.Configure("실전", "", pauseTime: false).Goal("더미 4개 부수기");
            wave.SetTarget(targetPrefab);

            ComboBindStep bind = Step<ComboBindStep>();
            bind.Configure("콤보 만들기", "", pauseTime: false);
            bind.SetRecommended(RecommendedCombo);

            return TutorialSequence.Create(MainMenuScene, false,
                basic,
                weapon,
                ultimate,
                Step<SkillStatueStep>().Configure("스킬 석상", "", pauseTime: false),
                bind,
                combo,
                finisher,
                wave,
                Step<HealStep>().Configure("회복", "", pauseTime: false).Goal("회복 석상 {F}, 1골드당 체력 1"),
                Step<InfoStep>().Configure("훈련 완료", "", pauseTime: false, resumeHint: "{Confirm} 메인 화면으로"));
        }

        private static ActionStep Action(ActionStep.ActionKind kind, SkillSlotId slot, string title, string goal)
        {
            ActionStep step = Step<ActionStep>().Set(kind, slot, uses: 1);
            step.Configure(title, "", pauseTime: false).Goal(goal);
            return step;
        }

        private static T Step<T>() where T : TutorialStep => ScriptableObject.CreateInstance<T>();
    }
}
