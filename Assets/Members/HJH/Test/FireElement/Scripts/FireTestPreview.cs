#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public static class FireTestPreview
    {
        public static IEnumerator Run(FireElementRig rig)
        {
            yield return new WaitForSecondsRealtime(2f);
            foreach (GameObject target in rig.Targets)
                if (target != null)
                    target.SetActive(false);

            Camera cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            right.y = 0f;
            right.Normalize();
            Vector3 spot = rig.Player.transform.position + right * 3.5f;
            spot.y = FireFx.GroundY(spot + Vector3.up);

            string only = File.ReadAllText("Captures/_fire_preview.txt").Trim();
            File.Delete("Captures/_fire_preview.txt");
            bool All(string name) => only == "" || only == "all" || only.Contains(name);

            Time.timeScale = 0.4f;
            if (All("explosion"))
            {
                FireFx.Explosion(spot + Vector3.up * 1.1f, 2.56f);
                yield return Frames("explosion", 12, 0.09f);
                yield return new WaitForSecondsRealtime(1.5f);
            }
            if (All("mini"))
            {
                FireFx.Explosion(spot + Vector3.up * 1.1f, 1.0f, false);
                yield return Frames("mini", 6, 0.09f);
                yield return new WaitForSecondsRealtime(1f);
            }
            if (All("pop"))
            {
                FireFx.StackPop(spot + Vector3.up * 1.1f);
                yield return Frames("pop", 4, 0.07f);
                FireFx.Crack(spot + Vector3.up * 1.1f);
                yield return Frames("crack", 4, 0.07f);
                FireFx.Reflux(spot);
                yield return Frames("reflux", 5, 0.1f);
                yield return new WaitForSecondsRealtime(1f);
            }
            if (All("aura"))
            {
                var holder = new GameObject("PreviewAura");
                holder.transform.position = spot + Vector3.up * 1.1f;
                GameObject aura = FireFx.Aura(holder.transform);
                aura.transform.localScale = Vector3.one * 1.1f;
                FireFx.SetEmitting(aura, true);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Frames("aura", 3, 0.3f);
                Object.Destroy(holder);
            }
            if (All("zone"))
            {
                var holder = new GameObject("PreviewZone");
                holder.transform.position = spot;
                GameObject zone = FireFx.GroundFire(holder.transform, 3.2f);
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Frames("zone", 4, 0.4f);
                Object.Destroy(holder);
            }
            if (All("spark"))
            {
                var holder = new GameObject("PreviewSpark");
                FireFx.SparkBody(holder.transform, 1.5f);
                float t = 0f;
                int shot = 0;
                while (t < 1f)
                {
                    t += Time.unscaledDeltaTime;
                    holder.transform.position = spot + Vector3.up * 1.2f + right * Mathf.Lerp(-3f, 3f, t);
                    if (t > 0.35f + shot * 0.12f && shot < 4)
                        Shot($"p_spark_{shot++}");
                    yield return null;
                }
                Object.Destroy(holder);
            }
            Time.timeScale = 1f;
            Debug.Log("[FireTest] preview done");
        }

        private static IEnumerator Frames(string name, int count, float gap)
        {
            for (int i = 0; i < count; i++)
            {
                Shot($"p_{name}_{i}");
                yield return new WaitForSecondsRealtime(gap);
            }
        }

        private static void Shot(string name)
        {
            Directory.CreateDirectory("Captures/fire_preview");
            ScreenCapture.CaptureScreenshot($"Captures/fire_preview/{name}.png");
        }
    }
}
#endif
