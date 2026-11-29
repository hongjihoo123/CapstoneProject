using Assets.Members.HJH._02.Scripts.Char.Character;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class FeelDemoMenu
    {
        [MenuItem("HJH/디버그/전투 연출 시연 - 보스전 (다음 플레이)")]
        private static void Boss() => Toggle("boss");

        [MenuItem("HJH/디버그/전투 연출 시연 - 일반 방 (다음 플레이)")]
        private static void Room() => Toggle("room");

        [MenuItem("HJH/디버그/전투 연출 시연 - 끄기")]
        private static void Off() => Toggle("");

        private static void Toggle(string mode)
        {
            SessionState.SetString(FeelDemo.SessionKey, mode);
            Debug.Log($"[FeelDemo] 모드 '{mode}'");
        }
    }
}
