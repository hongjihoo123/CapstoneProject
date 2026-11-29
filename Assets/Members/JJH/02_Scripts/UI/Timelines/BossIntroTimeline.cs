using UnityEngine;
using UnityEngine.Playables;
using Members.JJH._02_Scripts.UI;
using Members.JJH._02_Scripts.Agents.Enemies;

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

        private void Start()
        {
            bossHealthUI.gameObject.SetActive(false);

            director.stopped += HandleTimelineStopped;
            director.Play();
        }

        private void OnDestroy()
        {
            director.stopped -= HandleTimelineStopped;
        }

        private void HandleTimelineStopped(PlayableDirector playableDirector)
        {
            bossHealthUI.ShowHealthBar();
            boss.StartBehavior();
        }
    }
}
