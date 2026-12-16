using UnityEngine;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using UnityEngine.AI;

namespace Assets.Members.HJH.TEST.FireElement
{
    public static class FireFx
    {
        public static readonly Color Orange = new(1f, 0.48f, 0.12f, 1f);
        public static readonly Color Hot = new(1f, 0.82f, 0.3f, 1f);

        private const string PrefabDir = "Assets/Members/HJH/Test/FireElement/Prefabs/";
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static bool _warned;

        private static GameObject Prefab(string name)
        {
            FireElementKit kit = FireElementKit.Instance;
            GameObject prefab = kit != null ? kit.Find(name) : null;
            if (prefab == null)
                prefab = FireTestAssets.Load<GameObject>(PrefabDir + name + ".prefab");
            if (prefab == null && !_warned)
            {
                _warned = true;
                Debug.LogWarning("[Fire] 불 이펙트 프리팹이 없습니다. 메뉴 HJH/불 노드/게임 연결 에셋 만들기를 실행하세요: " + name);
            }
            return prefab;
        }

        private static GameObject Spawn(string name, Vector3 position, float scale, float life)
        {
            GameObject prefab = Prefab(name);
            if (prefab == null)
                return null;
            GameObject go = Object.Instantiate(prefab, position, Quaternion.identity);
            go.transform.localScale = Vector3.one * scale;
            Object.Destroy(go, life);
            return go;
        }

        public static float GroundY(Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                return hit.position.y;
            return position.y - 1.1f;
        }

        public static GameObject Aura(Transform parent)
        {
            GameObject prefab = Prefab("FX_FireAura");
            if (prefab == null)
                return null;
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = "FireAura";
            return go;
        }

        public static void SetEmitting(GameObject go, bool on)
        {
            if (go == null)
                return;
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var emission = ps.emission;
                emission.enabled = on;
                if (on && !ps.isPlaying)
                    ps.Play();
            }
        }

        private const float BusyWindow = 0.35f;
        private const int BusyLimit = 2;
        private static readonly System.Collections.Generic.Queue<float> RecentBig = new();

        public static void Explosion(Vector3 position, float radius, bool smoke = true)
        {
            bool small = radius < 1.2f;
            if (!small)
            {
                while (RecentBig.Count > 0 && Time.time - RecentBig.Peek() > BusyWindow)
                    RecentBig.Dequeue();
                if (RecentBig.Count >= BusyLimit)
                {
                    small = true;
                    radius = Mathf.Min(radius, 1.1f);
                }
                else
                {
                    RecentBig.Enqueue(Time.time);
                }
            }
            var ground = new Vector3(position.x, GroundY(position), position.z);
            SodFire.Blast(ground, radius * (small ? 0.7f : 0.6f));
        }

        public static void StackPop(Vector3 center) => Spawn("FX_FireStackPop", center, 1f, 2f);

        public static void Crack(Vector3 center) => Spawn("FX_FireCrack", center, 1f, 2f);

        public static void Reflux(Vector3 feet) => Spawn("FX_FireReflux", new Vector3(feet.x, GroundY(feet + Vector3.up), feet.z), 1f, 2.5f);

        public static void SparkBody(Transform parent, float scale)
        {
            GameObject prefab = Prefab("FX_FireSparkBody");
            if (prefab == null)
                return;
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = "Body";
            go.transform.localScale = Vector3.one * scale;
        }

        public static GameObject GroundFire(Transform parent, float radius)
        {
            GameObject prefab = Prefab("FX_FireZone");
            if (prefab == null)
                return null;
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = "GroundFire";
            go.transform.localScale = Vector3.one * radius;

            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                float area = ps.name is "Flames" or "Embers" ? radius * radius : ps.name is "Rim" or "Smoke" ? radius : 1f;
                var emission = ps.emission;
                emission.rateOverTimeMultiplier *= area;
            }
            FadeScorch(go, 1f);
            return go;
        }

        public static void FadeScorch(GameObject groundFire, float alpha)
        {
            if (groundFire == null)
                return;
            Transform sheet = groundFire.transform.Find("Sheet");
            if (sheet != null && sheet.TryGetComponent(out MeshRenderer sheetRenderer))
                sheetRenderer.material.SetFloat(FadeId, alpha);
            Transform scorch = groundFire.transform.Find("Scorch");
            if (scorch == null || !scorch.TryGetComponent(out MeshRenderer renderer))
                return;
            renderer.material.SetColor(TintId, new Color(1f, 1f, 1f, alpha * 0.75f));
        }
    }
}
