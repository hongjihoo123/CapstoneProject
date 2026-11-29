using UnityEngine;
using UnityEngine.Playables;
using Members.JJH._02_Scripts.UI;

namespace Members.JJH._02_Scripts.UI.Timelines
{
    public class BossIntroTimeline : MonoBehaviour
    {
        [Header("Timeline")]
        [SerializeField] private PlayableDirector director;

        [Header("UI")]
        [SerializeField] private BossHealthUI bossHealthUI;

        private void Start()
        {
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
        }
    }
}
