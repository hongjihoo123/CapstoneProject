using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char
{
    public static class TimeScaleReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Time.timeScale = 1f;
    }
}
