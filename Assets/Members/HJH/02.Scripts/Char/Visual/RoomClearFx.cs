using Assets.Members.HJH._02.Scripts.Char.Audio;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public static class RoomClearFx
    {
        private static readonly Color Gold = new(1f, 0.82f, 0.4f);

        public static void Play()
        {
            PlayerAgent player = Object.FindFirstObjectByType<PlayerAgent>();
            if (player == null || !player.IsAlive)
                return;

            HitFeel.Play(0.1f, 0.35f);
            HitFeel.SlowMo(0.25f, 1.3f, 0.5f);
            HitFeel.Zoom(0.14f, 1.4f, 0.45f);
            ScreenPulse.Play(Gold, 0.55f, 0.6f);

            Vector3 ground = player.transform.position + Vector3.up * 0.1f;
            Fx.Shockwave(ground, Gold, 5f);
            Fx.After(0.15f, () => Fx.Shockwave(ground, Color.white, 9f));
            Fx.After(0.3f, () => Fx.Shockwave(ground, Gold, 14f));
            Fx.PopText(ground + Vector3.up * 2.6f, "전멸!", Gold, 2f);

            if (SoundManager.Library != null)
                SoundManager.Play(SoundManager.Library.heavyImpact, ground, 1f, 0.7f);
        }
    }
}
