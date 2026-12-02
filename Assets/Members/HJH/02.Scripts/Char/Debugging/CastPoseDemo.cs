using System.Collections;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill;
using Assets.Members.HJH._02.Scripts.Char.TopDown;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public sealed class CastPoseDemo : MonoBehaviour
    {
        public const string SessionKey = "HJH.CastPoseDemo";
        private const float Gap = 3f;

        private PlayerAgent _player;
        private readonly List<SkillData> _skills = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool(SessionKey, false))
                return;

            var go = new GameObject("CastPoseDemo");
            DontDestroyOnLoad(go);
            var demo = go.AddComponent<CastPoseDemo>();
            demo.Collect();
            demo.StartCoroutine(demo.Run());
#endif
        }

        private void Collect()
        {
#if UNITY_EDITOR
            var used = new HashSet<CastMotion>();
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:ElementSkillBase", new[] { "Assets/Members/HJH/05.Data/Skill/Element" }))
            {
                var skill = UnityEditor.AssetDatabase.LoadAssetAtPath<ElementSkillBase>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (skill != null && skill.Motion != CastMotion.None && used.Add(skill.Motion))
                    _skills.Add(skill);
            }
#endif
        }

        private void Update()
        {
            if (_player != null && _player.IsAlive)
                _player.Heal(9999f);
        }

        private IEnumerator Run()
        {
            while (_player == null || _player.SkillFsm == null)
            {
                _player = FindFirstObjectByType<PlayerAgent>();
                yield return null;
            }
            yield return new WaitForSecondsRealtime(2f);

            SkillData original = _player.SkillFsm.GetSkill(SkillSlotId.Basic1);
            var input = new PressInput();
            foreach (SkillData skill in _skills)
            {
                Vector3 forward = _player.transform.forward;
                forward.y = 0f;
                TopDownAimController.ScriptedAimPoint = _player.transform.position + forward.normalized * 6f;
                _player.SkillFsm.ForceIdle();
                _player.SkillFsm.Equip(SkillSlotId.Basic1, skill);
                _player.SkillFsm.ResolveInput(input);
                Debug.Log($"[CastPoseDemo] {Time.realtimeSinceStartup:0.00} {skill.name} ({((ElementSkillBase)skill).Motion})");
                yield return new WaitForSecondsRealtime(Gap);
            }

            TopDownAimController.ScriptedAimPoint = null;
            if (original != null)
                _player.SkillFsm.Equip(SkillSlotId.Basic1, original);
            Debug.Log("[CastPoseDemo] DONE");
        }

        private sealed class PressInput : ISkillInputSource
        {
            public bool WasSkillPressed(SkillSlotId slot) => slot == SkillSlotId.Basic1;
            public bool IsSkillHeld(SkillSlotId slot) => false;
            public bool WasSkillReleased(SkillSlotId slot) => slot == SkillSlotId.Basic1;
            public bool WasCancelPressed() => false;
            public bool WasJumpPressed() => false;
        }
    }
}
