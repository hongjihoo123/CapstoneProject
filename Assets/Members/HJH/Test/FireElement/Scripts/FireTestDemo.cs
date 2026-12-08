#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Members.JJH._02_Scripts.Agents.Enemies;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public static class FireTestDemo
    {
        public static IEnumerator Run(FireElementRig rig)
        {
            yield return new WaitForSecondsRealtime(2.5f);
            var context = rig.Context;
            var skill = rig.Fireball;
            AbstractEnemy A(int i) => rig.Targets[i] != null ? rig.Targets[i].GetComponent<AbstractEnemy>() : null;

            rig.Set(0, 0, true); rig.Set(1, 1, true); rig.Set(2, 0, true);
            Shot("0_ready");
            AbstractEnemy first = A(0);
            for (int i = 1; i < rig.Targets.Count; i++)
                if (rig.Targets[i] != null)
                    rig.Targets[i].SetActive(false);
            FireStackTarget stack = FireStackTarget.Of(first, rig);
            for (int i = 0; i < 20 && stack.Stacks < 3; i++)
            {
                rig.ApplyFireHit(first, context, skill);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Shot("1_stack3");
            for (int i = 0; i < 20 && stack.Stacks < FireElementRig.Cap; i++)
            {
                rig.ApplyFireHit(first, context, skill);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Time.timeScale = 0.35f;
            for (int i = 0; i < 12; i++)
            {
                Shot("2_boom" + i);
                yield return new WaitForSecondsRealtime(0.08f);
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("2_after");
            for (int i = 1; i < rig.Targets.Count; i++)
                if (rig.Targets[i] != null)
                    rig.Targets[i].SetActive(true);
            Shot("3_sparks");
            yield return new WaitForSecondsRealtime(0.7f);
            Shot("4_zone");
            yield return new WaitForSecondsRealtime(1.2f);
            Shot("5_after");

            rig.KillNearest();
            yield return new WaitForSecondsRealtime(0.25f);
            Shot("6_death");
            yield return new WaitForSecondsRealtime(1.2f);
            Shot("7_after_death");

            rig.SpawnTargets();
            yield return new WaitForSecondsRealtime(2f);
            rig.Set(0, 1, true); rig.Set(1, 0, true); rig.Set(2, 1, true); rig.Set(1, 0, true);
            AbstractEnemy a = A(0);
            AbstractEnemy b = A(1);
            for (int i = 0; i < 4; i++)
            {
                rig.ApplyFireHit(a, context, skill);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            rig.ApplyFireHit(b, context, skill);
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("8_spread_before");
            if (a != null && a.IsAlive)
                context.DealDamage(a, 99999f, skill);
            yield return new WaitForSecondsRealtime(0.45f);
            Shot("9_spread");
            yield return new WaitForSecondsRealtime(1.2f);
            Shot("10_spread_after");
            Debug.Log("[FireTest] demo done");
        }

        private static void Shot(string name)
        {
            Directory.CreateDirectory("Captures/fire_test");
            ScreenCapture.CaptureScreenshot($"Captures/fire_test/{name}.png");
        }
    }
}
#endif
