using System.Collections;
using System.IO;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH.TEST.FireElement;
using UnityEngine;

namespace Members.HJH.Test
{
    public class SodFireDemo : MonoBehaviour
    {
        [SerializeField] private float radius = 1.5f;
        [SerializeField] private float slow = 0.25f;
        [SerializeField] private int frames = 16;
        [SerializeField] private float gap = 0.2f;

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(2f);
            if (File.Exists("Captures/_fire_nodes.txt"))
            {
                File.Delete("Captures/_fire_nodes.txt");
                yield return FireNodes();
                yield break;
            }
            Directory.CreateDirectory("Captures/sod_demo");
            Time.timeScale = slow;
            GunnerFx.DashBlast(new Vector3(-7f, 0f, -2f), new Vector3(-6.3f, 1f, -2f), Vector3.right, 5f, 120f, GunnerFx.Teal);
            GunnerFx.CannonExplode(new Vector3(0f, 0f, 3f), GunnerFx.Teal);
            GunnerFx.ChargedShot(new Vector3(6f, 1f, -3f), new Vector3(6f, 1f, 6f), GunnerFx.Teal, 1f);
            GunnerFx.Shot(new Vector3(-3f, 1f, -3f), Vector3.forward, GunnerFx.Teal, true);
            GunnerFx.Shot(new Vector3(-4.5f, 1f, -3f), Vector3.forward, GunnerFx.Teal, false);
            GunnerFx.CannonFire(new Vector3(0f, 1.2f, -5f), new Vector3(0f, 0f, -5f), Vector3.forward, GunnerFx.Teal);
            for (int i = 0; i < frames; i++)
            {
                ScreenCapture.CaptureScreenshot($"Captures/sod_demo/f{i:00}.png");
                yield return new WaitForSecondsRealtime(gap);
            }
            Time.timeScale = 1f;
        }

        private IEnumerator FireNodes()
        {
            Directory.CreateDirectory("Captures/fire_nodes");

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.position = new Vector3(-5f, 1f, -2.5f);
            var holder = new GameObject("Aura");
            holder.transform.position = new Vector3(-5f, 1.1f, -2.5f);
            GameObject aura = FireFx.Aura(holder.transform);
            if (aura != null)
                aura.transform.localScale = Vector3.one * 1.1f;

            var zone = new GameObject("Zone");
            zone.transform.position = new Vector3(0f, 0f, -2f);
            FireFx.GroundFire(zone.transform, 2.2f);

            var spark = new GameObject("Spark");
            spark.transform.position = new Vector3(3f, 1.2f, -2.5f);
            FireFx.SparkBody(spark.transform, 1.5f);

            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = slow;
            FireFx.StackPop(new Vector3(-6f, 1.1f, 2.5f));
            FireFx.Crack(new Vector3(-2.5f, 1.1f, 2.5f));
            FireFx.Reflux(new Vector3(1.5f, 0.1f, 2.5f));
            SodFire.Blast(new Vector3(5.5f, 0f, 2.5f), 1.2f);
            float start = Time.time;
            for (int i = 0; i < 12; i++)
            {
                float until = Time.realtimeSinceStartup + gap * 0.6f;
                while (Time.realtimeSinceStartup < until)
                {
                    spark.transform.position = new Vector3(Mathf.Min(3f + (Time.time - start) * 6f, 7f), 1.2f, -2.5f);
                    yield return null;
                }
                ScreenCapture.CaptureScreenshot($"Captures/fire_nodes/f{i:00}.png");
            }
            Time.timeScale = 1f;
        }
    }
}
