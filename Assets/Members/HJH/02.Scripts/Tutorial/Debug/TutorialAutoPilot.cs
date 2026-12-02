#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.JJH._02_Scripts.ElementsSystem;
using Members.KYR._01.Scripts.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public sealed class TutorialAutoPilot : MonoBehaviour
    {
        private const string Flag = "Captures/_tutorial_auto.txt";
        private const string LogPath = "Captures/_tutorial_auto_log.txt";
        private const string ShotDir = "Captures/tutorial_auto";

        private readonly StringBuilder _log = new();
        private TutorialStep _lastStep;
        private int _shot;
        private bool _menuAnswered;
        private bool _finished;
        private float _start;
        private PlayerAgent _watched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!File.Exists(Flag))
                return;
            File.Delete(Flag);
            var go = new GameObject("TutorialAutoPilot");
            DontDestroyOnLoad(go);
            go.AddComponent<TutorialAutoPilot>();
            if (Directory.Exists(ShotDir))
                foreach (string f in Directory.GetFiles(ShotDir, "*.png"))
                    File.Delete(f);
            Directory.CreateDirectory(ShotDir);
        }

        private void Log(string line)
        {
            string text = $"[{Time.unscaledTime - _start,6:0.0}s] {line}";
            _log.AppendLine(text);
            Debug.Log("[TutorialAuto] " + line);
            File.WriteAllText(LogPath, _log.ToString());
        }

        private void Shot(string name)
        {
            string path = $"{ShotDir}/{++_shot:00}_{name}.png";
            ScreenCapture.CaptureScreenshot(path);
            Log("shot " + path);
        }

        private IEnumerator Start()
        {
            _start = Time.unscaledTime;
            Log("start, scene " + SceneManager.GetActiveScene().name);

            while (!_finished)
            {
                string scene = SceneManager.GetActiveScene().name;
                MainMenuScreen menu = FindFirstObjectByType<MainMenuScreen>();
                if (menu != null)
                {
                    yield return Wait(1.5f);
                    if (!_menuAnswered)
                    {
                        Shot("menu_question");
                        yield return Wait(0.5f);
                        _menuAnswered = true;
                        Log("메인 화면: 처음인가요? → 예");
                        menu.DebugAnswer(true);
                        yield return Wait(2f);
                        continue;
                    }

                    Shot("menu_after_tutorial");
                    Log($"메인 화면으로 돌아옴. 튜토리얼 완료 기록={TutorialSession.EverCompleted}, Active={TutorialSession.Active}");
                    Log("AUTO DONE");
                    _finished = true;
                    break;
                }

                TutorialDirector director = TutorialDirector.Current;
                if (director == null || director.CurrentStep == null)
                {
                    yield return null;
                    continue;
                }

                if (director.Context.Player != null && director.Context.Player != _watched)
                {
                    _watched = director.Context.Player;
                    foreach (SkillSlotId slot in SkillSlots.All)
                    {
                        SkillData data = _watched.SkillFsm != null ? _watched.SkillFsm.GetSkill(slot) : null;
                        Log($"  장착 {slot}: {(data != null ? data.name : "비어 있음")}");
                    }
                    _watched.DamageTaken += (amount, source) =>
                        Log($"  !! 플레이어 피격 {amount:0.#} from {(source != null ? source.name : "null")} (HP 남음 {(_watched.Health != null ? _watched.Health.CurrentHealth : -1f):0})");
                }

                TutorialStep step = director.CurrentStep;
                if (step != _lastStep)
                {
                    _lastStep = step;
                    Log($"{scene}: 단계 {director.Context.StepIndex + 1}/{director.Context.StepCount} {step.name} (paused={director.IsPaused}, timeScale={Time.timeScale})");
                    yield return Wait(0.6f);
                    Shot($"{scene}_{director.Context.StepIndex + 1:00}_{step.GetType().Name}");
                    yield return Wait(0.3f);
                }

                yield return Drive(director, step);
            }
        }

        private IEnumerator Drive(TutorialDirector director, TutorialStep step)
        {
            TutorialContext ctx = director.Context;

            if (director.IsPaused)
            {
                Log($"  시간 정지 확인 timeScale={Time.timeScale} → 확인 입력");
                ctx.Input.DebugPress(confirm: true);
                yield return null;
                yield return null;
                Log($"  재개 timeScale={Time.timeScale}");
                yield break;
            }

            switch (step)
            {
                case PickScreenStep pick:
                    yield return Wait(1f);
                    if (pick.Task == PickScreenStep.PickTask.Start)
                    {
                        Log("  픽 화면: 1번 캐릭터로 시작");
                        (ctx.Pick as CharacterPickScreen)?.DebugPick(0);
                        yield return Wait(3f);
                    }
                    else
                    {
                        ctx.Input.DebugPress(space: true);
                        yield return null;
                    }
                    break;

                case OutUpgradeStep upgrade:
                    yield return Wait(1f);
                    if (upgrade.Task == OutUpgradeStep.UpgradeTask.Open)
                    {
                        (ctx.Pick as CharacterPickScreen)?.OpenOutUpgrade();
                    }
                    else if (SkillTreeScreen.IsOpen)
                    {
                        if (upgrade.Task == OutUpgradeStep.UpgradeTask.Close)
                        {
                            SkillTreeScreen.Current.Close();
                        }
                        else
                        {
                            SkillTreeScreen.Current.ShowNextRecommended();
                            yield return Wait(0.5f);
                            SkillTreeScreen.Current.OnLearnClicked();
                        }
                    }
                    yield return Wait(0.8f);
                    break;

                case MoveStep:
                    if (ctx.Player != null)
                    {
                        Vector3 forward = ctx.Player.transform.forward;
                        forward.y = 0f;
                        ctx.Player.Teleport(ctx.Player.transform.position + forward.normalized * 0.15f);
                    }
                    yield return null;
                    break;

                case ActionStep action:
                    if (action.Kind == ActionStep.ActionKind.BasicAttack)
                    {
                        ctx.DebugCountBasicAttack();
                        Log("  기본 공격 1회 (카운트)");
                    }
                    else
                    {
                        yield return Cast(ctx, action.Slot);
                    }
                    yield return Wait(0.8f);
                    yield return KillTargets(ctx);
                    yield return Wait(1.5f);
                    break;

                case ComboStep combo:
                    var recipe = combo.Planned;
                    if (recipe.Sequence != null)
                    {
                        Log($"  콤보 {recipe.Name} 시도");
                        var usedSlots = new System.Collections.Generic.List<SkillSlotId>();
                        foreach (ElementType element in recipe.Sequence)
                        {
                            if (SlotFor(ctx, element, usedSlots, out SkillSlotId slot))
                            {
                                usedSlots.Add(slot);
                                yield return Cast(ctx, slot);
                            }
                            yield return Wait(0.4f);
                            Shot($"combo_{element}");
                            yield return Wait(0.6f);
                        }
                        Log($"  콤보 성공 수={ctx.CombosLanded}");
                    }
                    yield return Wait(2.5f);
                    break;

                case SkillStatueStep:
                {
                    var swap = FindFirstObjectByType<SkillSwap.SkillSwapInteractor>();
                    SkillSlotId[] targets = { SkillSlotId.Basic1, SkillSlotId.Basic2 };
                    int next = 0;
                    foreach (SkillSwap.SkillPickup pickup in new System.Collections.Generic.List<SkillSwap.SkillPickup>(SkillSwap.SkillPickup.All))
                    {
                        if (swap == null || pickup.Skill == null || next >= targets.Length)
                            break;
                        if (!pickup.Skill.TryGetElement(out ElementType e) || (e != ElementType.Electric && e != ElementType.Earth))
                            continue;
                        ctx.Player.Teleport(pickup.transform.position + new Vector3(-1f, 0.3f, -1f));
                        yield return Wait(0.8f);
                        Shot("statue_near");
                        swap.DebugSwap(pickup, targets[next++]);
                        yield return Wait(0.8f);
                    }
                    break;
                }

                case FinisherStep:
                {
                    var chain = FindFirstObjectByType<Element.ElementComboChain>();
                    chain?.GetType().GetMethod("TryArm", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(chain, null);
                    yield return Wait(0.6f);
                    Shot("finisher_armed");
                    yield return Cast(ctx, SkillSlotId.Weapon);
                    yield return Wait(0.8f);
                    yield return KillTargets(ctx);
                    yield return Wait(1.2f);
                    break;
                }

                case HealStep:
                {
                    var shrine = FindFirstObjectByType<Quest.HealShrine>();
                    if (shrine != null && ctx.Player != null)
                        ctx.Player.Teleport(shrine.transform.position + new Vector3(-1.5f, 0.3f, -1.5f));
                    yield return Wait(1.5f);
                    Shot("heal_near");
                    shrine?.TryHeal();
                    yield return Wait(1.5f);
                    break;
                }

                case InfoStep:
                    yield return Wait(1f);
                    ctx.Input.DebugPress(confirm: true);
                    yield return Wait(1f);
                    break;

                case ComboBindStep binder:
                {
                    var station = FindFirstObjectByType<Element.ComboBindStation>();
                    if (station != null && ctx.Player != null)
                        ctx.Player.Teleport(station.transform.position + new Vector3(-1.5f, 0.3f, -1.5f));
                    yield return Wait(0.6f);
                    station?.Open();
                    ComboBindPanel panel = ComboBindPanel.Current;
                    if (panel != null)
                    {
                        while (panel.Sequence.Count > 0)
                            panel.RemoveLast();
                        foreach (ElementType e in binder.Recommended)
                            panel.Add(e);
                        Shot("combo_bind");
                        yield return Wait(0.5f);
                        Log($"  콤보 바인딩 저장 {panel.Save()}");
                    }
                    yield return Wait(1.5f);
                    break;
                }

                case ClearRoomStep:
                    yield return ClearRoom(ctx);
                    break;

                case TargetWaveStep:
                    yield return Wait(0.8f);
                    yield return KillTargets(ctx);
                    yield return Wait(1.5f);
                    break;

                default:
                    yield return null;
                    break;
            }
        }

        private static bool SlotFor(TutorialContext ctx, ElementType element, System.Collections.Generic.List<SkillSlotId> used, out SkillSlotId found)
        {
            SkillStateModule skills = ctx.Player != null ? ctx.Player.SkillFsm : null;
            found = default;
            bool any = false;
            foreach (SkillSlotId slot in SkillSlots.All)
            {
                SkillData skill = skills != null ? skills.GetSkill(slot) : null;
                if (skill == null || !skill.TryGetElement(out ElementType e) || e != element)
                    continue;
                if (!any || !used.Contains(slot))
                {
                    found = slot;
                    any = true;
                    if (!used.Contains(slot))
                        break;
                }
            }
            return any;
        }

        private IEnumerator Cast(TutorialContext ctx, SkillSlotId slot)
        {
            SkillStateModule skills = ctx.Player != null ? ctx.Player.SkillFsm : null;
            if (skills == null)
                yield break;

            int before = ctx.SkillUses(slot);
            var input = new FakeInput(slot);
            for (int frame = 0; frame < 6; frame++)
            {
                input.Frame = frame;
                skills.ResolveInput(input);
                yield return null;
            }
            Log($"  스킬 {slot} 입력 → 사용 {before} → {ctx.SkillUses(slot)}");
        }

        private IEnumerator KillTargets(TutorialContext ctx)
        {
            foreach (RoomClearIgnore target in FindObjectsByType<RoomClearIgnore>(FindObjectsSortMode.None))
            {
                var enemy = target.GetComponentInChildren<AbstractEnemy>();
                if (enemy != null && enemy.IsAlive)
                {
                    enemy.TakeDamage(999999f, ctx.Player != null ? ctx.Player.gameObject : null);
                    Log("  연습용 적 처치: " + target.name);
                }
            }
            yield return null;
        }

        private IEnumerator ClearRoom(TutorialContext ctx)
        {
            ctx.Player?.Heal(1000f);

            if (ctx.TryGetGuideTarget(out Vector3 point) && ctx.Player != null)
            {
                ctx.Player.Teleport(point + Vector3.up * 0.5f + Vector3.back * 2f);
                Log($"  이동 → {point}, 남은 적 {(ctx.Tracker != null ? ctx.Tracker.Total - ctx.Tracker.Kills : -1)}");
            }
            yield return Wait(1.5f);

            for (int hit = 0; hit < 8; hit++)
            {
                foreach (AbstractEnemy enemy in FindObjectsByType<AbstractEnemy>(FindObjectsSortMode.None))
                {
                    if (enemy != null && enemy.IsAlive && enemy.EnemyData != null)
                        enemy.TakeDamage(enemy.EnemyData.Health * 0.2f + 1f, ctx.Player != null ? ctx.Player.gameObject : null);
                }
                yield return Wait(0.6f);
            }
            Log($"  처치 후 {ctx.Tracker?.Kills}/{ctx.Tracker?.Total} cleared={ctx.Tracker?.IsCleared}");
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
                yield return null;
        }

        private sealed class FakeInput : ISkillInputSource
        {
            private readonly SkillSlotId _slot;
            public int Frame;
            public FakeInput(SkillSlotId slot) => _slot = slot;
            public bool WasSkillPressed(SkillSlotId slot) => slot == _slot && Frame == 0;
            public bool IsSkillHeld(SkillSlotId slot) => slot == _slot && Frame < 3;
            public bool WasSkillReleased(SkillSlotId slot) => slot == _slot && Frame == 3;
            public bool WasCancelPressed() => false;
            public bool WasJumpPressed() => false;
        }
    }
}
#endif
