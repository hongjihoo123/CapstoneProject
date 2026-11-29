using Assets.Members.HJH._02.Scripts.Char.Character;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class ResultScreenDemoMenu
    {
        private const string BossMenu = "HJH/디버그/결과 화면 시연 - 보스 처치 (다음 플레이)";
        private const string DeathMenu = "HJH/디버그/결과 화면 시연 - 사망 (다음 플레이)";

        [MenuItem(BossMenu)]
        private static void Boss() => Toggle("boss");

        [MenuItem(DeathMenu)]
        private static void Death() => Toggle("death");

        [MenuItem(BossMenu, true)]
        private static bool BossChecked() => Check(BossMenu, "boss");

        [MenuItem(DeathMenu, true)]
        private static bool DeathChecked() => Check(DeathMenu, "death");

        private static void Toggle(string mode)
        {
            bool on = SessionState.GetString(ResultScreenDemo.SessionKey, "") != mode;
            SessionState.SetString(ResultScreenDemo.SessionKey, on ? mode : "");
            Debug.Log($"[ResultDemo] {mode} {(on ? "켜짐" : "꺼짐")}");
        }

        private static bool Check(string menu, string mode)
        {
            Menu.SetChecked(menu, SessionState.GetString(ResultScreenDemo.SessionKey, "") == mode);
            return true;
        }
    }
}
