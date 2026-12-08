using System.IO;
using System.Reflection;
using Members.KYR._01.Scripts.Player;
using Members.KYR._01.Scripts.SkillUpgrade;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HJH.EditorTools
{
    public static class UpgradeShrineKeyCheck
    {
        private const string Flag = "HJH.UpgradeKeyCheck";
        private const string Scene = "Assets/Members/HJH/01.Scene/Map_Upgrade.unity";
        private const string Log = "Captures/_fkey.txt";
        private static double _start;
        private static int _stage;
        private static SkillUpgradeShrine _shrine;

        [MenuItem("HJH/디버그/업그레이드 석상 F키 검증")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            File.WriteAllText(Log, "start\n");
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            SessionState.SetBool(Flag, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            if (!SessionState.GetBool(Flag, false))
                return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Report(string text)
        {
            File.AppendAllText(Log, text + "\n");
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(Flag, false);
            EditorApplication.isPlaying = false;
        }

        private static bool IsOpen()
        {
            FieldInfo f = typeof(SkillUpgradeShrine).GetField("_open", BindingFlags.NonPublic | BindingFlags.Instance);
            return (bool)f.GetValue(_shrine);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
                return;

            if (_start == 0)
                _start = EditorApplication.timeSinceStartup;
            double t = EditorApplication.timeSinceStartup - _start;

            if (_stage == 0 && t > 4)
            {
                _shrine = Object.FindFirstObjectByType<SkillUpgradeShrine>();
                var player = Object.FindFirstObjectByType<PlayerAgent>();
                if (_shrine == null || player == null)
                {
                    Report("FAIL shrine=" + (_shrine != null) + " player=" + (player != null));
                    Finish();
                    return;
                }
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = _shrine.transform.position + new Vector3(0f, 0.2f, -1.2f);
                if (cc != null) cc.enabled = true;
                _stage = 1;
                _start = EditorApplication.timeSinceStartup;
                return;
            }

            if (_stage == 1 && t > 1.5)
            {
                Report("open before press = " + IsOpen() + " inside=" + typeof(SkillUpgradeShrine).GetField("_inside", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_shrine) + " kb=" + (Keyboard.current != null));
                var kb = Keyboard.current;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));

                _stage = 2;
                _start = EditorApplication.timeSinceStartup;
                return;
            }

            if (_stage == 2 && t > 0.5)
            {
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                Report("open after F = " + IsOpen());
                _stage = 3;
                Finish();
            }
        }
    }
}
