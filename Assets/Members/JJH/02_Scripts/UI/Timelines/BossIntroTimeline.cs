using UnityEngine;
using UnityEngine.Playables;
using Members.JJH._02_Scripts.UI;
using Members.JJH._02_Scripts.Agents.Enemies;
using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.Systems.EventChannelSystem;
using Members.JJH._02_Scripts.Systems.EventChannelSystem.Events;
using Members.KYR._01.Scripts.Currency;

namespace Members.JJH._02_Scripts.UI.Timelines
{
    public class BossIntroTimeline : MonoBehaviour
    {
        [Header("Timeline")]
        [SerializeField] private PlayableDirector director;

        [Header("Boss")]
        [SerializeField] private AbstractEnemy boss;

        [Header("UI")]
        [SerializeField] private BossHealthUI bossHealthUI;

        [Header("Map")]
        [SerializeField] private EventChannelSO mapChannel;

        private void Start()
        {
            bossHealthUI.gameObject.SetActive(false);
            boss.Health.OnDeathEvent.AddListener(HandleBossDeath);

            UiFocusService.Acquire(this);

            director.stopped += HandleTimelineStopped;
            director.Play();
        }

        private void OnDestroy()
        {
            director.stopped -= HandleTimelineStopped;

            if (boss != null && boss.Health != null)
                boss.Health.OnDeathEvent.RemoveListener(HandleBossDeath);

            UnlockPlayer();
        }

        private void HandleTimelineStopped(PlayableDirector playableDirector)
        {
            UnlockPlayer();
            bossHealthUI.ShowHealthBar();
            boss.StartBehavior();
        }

        private void HandleBossDeath()
        {
            if (mapChannel != null && mapChannel.HasListener<BossStageCompletedEvent>())
            {
                BossStageCompletedEvent evt = MapEvents.BossStageCompletedEvent.Init();
                mapChannel.RaiseEvent(evt);
                if (evt.CanContinue)
                {
                    RunSoul.Settle();
                    FirstRunReward.Pay();
                    return;
                }
            }

            BossClearOverlay overlay = FindFirstObjectByType<BossClearOverlay>();
            if (overlay != null)
                overlay.Show(boss);
        }

        private void UnlockPlayer()
        {
            UiFocusService.Release(this);
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
