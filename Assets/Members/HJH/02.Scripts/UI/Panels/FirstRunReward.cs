using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Assets.Members.HJH._02.Scripts.Tutorial;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public static class FirstRunReward
    {
        public static void Pay()
        {
            if (TutorialSession.Active || SceneManager.GetActiveScene().name == TutorialDefaults.StageScene)
                return;
            SkillTreeProgress.CompleteFirstRun();
        }
    }
}
