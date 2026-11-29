using System;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;

namespace Members.KYR._01.Scripts.Save
{
    // "진행 초기화": 게임을 처음 시작한 상태로 되돌린다. 화면 설정/볼륨(PlayerPrefs)은 그대로 둔다.
    // 지우는 것을 늘리려면 여기에 추가한다. save.json 에 넣은 데이터는 DeleteAll 로 같이 지워진다.
    public static class GameDataReset
    {
        // 초기화가 끝난 뒤 (UI 갱신 등)
        public static event Action Wiped;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Wiped = null;

        public static void WipeProgress()
        {
            // 1. 공용 저장 파일 (영구 재화 등)
            SaveSystem.DeleteAll();

            // 2. HJH 스킬 트리 진행 (PlayerPrefs). 소울을 0으로 만든 뒤 시작 소울을 다시 준다.
            SkillTreeProgress.WipeAll();

            Wiped?.Invoke();
        }
    }
}
