using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public static class TutorialDefaults
    {
        public const string ResourceFolder = "HJH/Tutorial/";
        public const string PickName = "Tutorial_Pick";
        public const string StageName = "Tutorial_Stage";
        public const string MainMenuScene = "MainMenu";
        public const string StageScene = "Map_Training";

        public const string PickComboTitle = "시작 콤보";
        public const string PickComboBody = "원소를 정해진 순서로 이어 쓰면 <b>콤보</b>가 터져 잠깐 강해집니다.\n두 콤보는 순서가 반대라 오르는 능력치가 다릅니다. 새 콤보는 게임 중 상점에서 만들 수 있습니다.";
        public const string BindTitle = "콤보 바인딩";
        public const string BindBody = "콤보 상점에서는 <b>나만의 콤보</b>를 만듭니다.\n원소를 2~4칸 순서대로 넣고 저장하면 추가됩니다. 상점 하나당 한 번, 최대 3개까지입니다.";

        public static TutorialSequence Load(string name)
        {
            var asset = Resources.Load<TutorialSequence>(ResourceFolder + name);
            if (asset != null)
                return asset;

            Debug.Log($"[Tutorial] {name} 에셋이 없어 기본 순서로 진행 (메뉴: HJH/튜토리얼/기본 튜토리얼 에셋 만들기)");
            return name == PickName ? CreatePick() : CreateStage(null);
        }

        public static TutorialSequence CreatePick() => TutorialSequence.Create("", true,
            Pick(PickScreenStep.PickTask.Character, "캐릭터 선택",
                "함께 떠날 캐릭터를 고릅니다.\n캐릭터마다 무기와 스킬이 달라 <b>싸우는 방식</b>이 바뀝니다.",
                "숫자 {1~3} 이나 초상화를 눌러 바꿔 보기",
                TutorialAnchorIds.PickPortraits),
            Pick(PickScreenStep.PickTask.Character, "스킬 살펴보기",
                "<b>패시브</b>는 저절로 발동하고, <b>우클릭 · 대시 · 궁극기</b>는 직접 씁니다.\n아이콘 아래 색 글자가 그 스킬의 <b>원소</b>입니다. Q/E 는 바꿔 낄 수 있는 자리입니다.",
                "아이콘에 마우스를 올려 설명 읽기",
                TutorialAnchorIds.PickSkills),
            Pick(PickScreenStep.PickTask.Combo, PickComboTitle, PickComboBody,
                "마음에 드는 콤보 하나 고르기",
                TutorialAnchorIds.PickCombos),
            Upgrade(OutUpgradeStep.UpgradeTask.Open, "아웃 업그레이드",
                "모험에서 <b>죽거나 보스를 잡으면</b> 소울을 받습니다. (중간에 메인 화면으로 나가면 못 받습니다)\n소울로 배운 강화는 <b>다음 판에도 계속</b> 남습니다. 처음 쓸 소울은 미리 드렸습니다.",
                "<b>아웃 업그레이드</b> 버튼 누르기",
                TutorialAnchorIds.PickOutUpgrade),
            Upgrade(OutUpgradeStep.UpgradeTask.Learn, "추천 경로 따라 배우기",
                "금색 <b>추천 경로</b> 칸을 누르면 다음에 배울 노드로 이동합니다.",
                "오른쪽 <b>배우기</b> 를 눌러 추천 노드 배우기",
                TutorialAnchorIds.TreeRoute),
            Upgrade(OutUpgradeStep.UpgradeTask.Close, "좋아요!",
                "남은 소울은 언제든 더 쓸 수 있고, 되돌리면 일부를 돌려받습니다.",
                "{ESC} 또는 <b>닫기</b> 로 돌아가기",
                ""),
            Pick(PickScreenStep.PickTask.Start, "게임 시작",
                "배운 강화는 지금부터 바로 적용됩니다.\n왕국 훈련장에서 튜토리얼이 이어집니다.",
                "<b>게임 시작</b> 누르기",
                TutorialAnchorIds.PickStart));

        private static TutorialStep Pick(PickScreenStep.PickTask task, string title, string body, string goal, string anchor) =>
            Step<PickScreenStep>().Set(task).Configure(title, body, anchor, pauseTime: false).Goal(goal);

        private static TutorialStep Upgrade(OutUpgradeStep.UpgradeTask task, string title, string body, string goal, string anchor) =>
            Step<OutUpgradeStep>().Set(task).Configure(title, body, anchor, pauseTime: false).Goal(goal);

        public static TutorialSequence CreateStage(GameObject targetPrefab)
        {
            ActionStep basic = Step<ActionStep>().Set(ActionStep.ActionKind.BasicAttack, uses: 1);
            basic.Configure("기본 공격", "마우스로 조준하고 {Fire} 으로 공격합니다.\n대기시간이 없어 가장 자주 쓰는 공격입니다.")
                .Goal("{Fire} 으로 앞의 훈련 더미 부수기");
            basic.SetTarget(targetPrefab);

            ActionStep weapon = Step<ActionStep>().Set(ActionStep.ActionKind.Skill, SkillSlotId.Weapon);
            weapon.Configure("무기 스킬", "{Weapon} 은 평타보다 강한 대신 <b>재사용 대기시간</b>이 있습니다.\n아래 스킬 칸이 다시 밝아지면 또 쓸 수 있습니다.")
                .Goal("{Weapon} 을 쓰고 더미 부수기");
            weapon.SetTarget(targetPrefab);

            ActionStep dash = Step<ActionStep>().Set(ActionStep.ActionKind.Skill, SkillSlotId.Dash);
            dash.Configure("대시", "{Dash} 를 누르면 움직이는 방향으로 빠르게 빠져나갑니다.\n바닥에 <b>공격 예고 표시</b>가 보이면 대시로 벗어나세요.")
                .Goal("{Dash} 로 한 번 대시하기");
            dash.SetTarget(null, spawn: false);

            ComboStep combo = Step<ComboStep>();
            combo.Configure("원소 콤보", "아래 순서대로 <b>끊기지 않게</b> 이어 쓰세요.\n성공하면 잠깐 강해지고 콤보 <b>스택</b>이 하나 쌓입니다.", TutorialAnchorIds.HudCombo)
                .Goal("→ 더미 부수기");
            combo.SetTarget(targetPrefab);

            ComboBindStep bind = Step<ComboBindStep>();
            bind.Configure(BindTitle, BindBody).Goal("화살표를 따라가 {F} → 콤보 하나 저장하기");

            ActionStep ultimate = Step<ActionStep>().Set(ActionStep.ActionKind.Skill, SkillSlotId.Ultimate);
            ultimate.Configure("궁극기", "{Ultimate} 는 가장 강한 기술입니다.\n콤보 스택이 있을 때 {Finisher} 를 누르고 스킬을 쓰면, <b>스택을 모두 써서</b> 더 세게 나갑니다.")
                .Goal("{Ultimate} 로 더미 부수기");
            ultimate.SetTarget(targetPrefab);

            TargetWaveStep wave = Step<TargetWaveStep>();
            wave.Configure("마무리 훈련", "배운 것을 자유롭게 써 보세요.\n화면 밖의 더미는 가장자리 <b>화살표</b>가 알려 줍니다.")
                .Goal("훈련장의 더미 전부 부수기");
            wave.SetTarget(targetPrefab);

            return TutorialSequence.Create(MainMenuScene, false,
                Step<InfoStep>().Configure(
                    "왕국 훈련장",
                    "원정 전에 기량을 점검합니다.\n설명이 뜬 동안은 <b>시간이 멈춥니다.</b> 시작하면 카드에 <b>할 일</b>만 남습니다."),
                Step<MoveStep>().Configure("이동", "{W A S D} 로 움직입니다.\n캐릭터는 항상 <b>마우스 쪽</b>을 바라봅니다.").Goal("{W A S D} 로 걸어 보기"),
                basic,
                weapon,
                dash,
                Step<InfoStep>().Configure(
                    "원소",
                    "스킬마다 <b>원소</b>가 있습니다. 스킬 칸 아래 동그란 아이콘이 그 원소입니다.\n원소를 정해진 순서로 이어 쓰면 <b>콤보</b>가 됩니다. 바로 해 봅시다.",
                    TutorialAnchorIds.HudSkillBar),
                combo,
                bind,
                ultimate,
                wave,
                Step<HealStep>().Configure(
                    "체력 회복",
                    "체력은 다음 방으로 넘어가도 <b>그대로 남습니다.</b>\n포탈 옆 <b>회복 재단</b>에서 골드를 내면 잃은 체력만큼 회복합니다. (골드 1 = 체력 1)")
                    .Goal("화살표를 따라가 {F} 로 체력 회복하기"),
                Step<InfoStep>().Configure(
                    "훈련 완료",
                    "수고하셨습니다!\n원정에서 <b>죽거나 보스를 잡으면</b> 소울을 받습니다. 캐릭터 선택 화면의 <b>아웃 업그레이드</b>에서 더 강해지세요.",
                    resumeHint: "{Confirm} 메인 화면으로"));
        }

        private static T Step<T>() where T : TutorialStep => ScriptableObject.CreateInstance<T>();
    }
}
