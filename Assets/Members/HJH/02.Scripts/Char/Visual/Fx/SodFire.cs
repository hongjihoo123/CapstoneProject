using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public static class SodFire
    {
        private const string Dir = "HJH/SodFire/";
        private static readonly Dictionary<string, GameObject> Cache = new();

        public static GameObject Prefab(string name)
        {
            if (Cache.TryGetValue(name, out GameObject cached) && cached != null)
                return cached;
            GameObject loaded = Resources.Load<GameObject>(Dir + name);
            Cache[name] = loaded;
            return loaded;
        }

        public static void Muzzle(Vector3 position, Vector3 direction, float scale, Transform carrier = null)
        {
            GameObject prefab = Prefab("FX_SodFire_Muzzle");
            if (prefab == null || direction.sqrMagnitude < 0.0001f)
                return;
            GameObject go = Object.Instantiate(prefab, position, Quaternion.LookRotation(direction));
            go.transform.localScale = Vector3.one * scale;
            if (carrier != null)
                go.transform.SetParent(carrier, true);
            Object.Destroy(go, 1.5f);
        }

        public static GameObject Blast(Vector3 position, float radius, float delay = 0f)
        {
            if (delay > 0f)
            {
                Fx.After(delay, () => Blast(position, radius));
                return null;
            }
            GameObject prefab = Prefab("FX_SodFire_Blast");
            if (prefab == null)
                return null;
            GameObject go = Object.Instantiate(prefab, position, Quaternion.identity);
            go.transform.localScale = Vector3.one * radius;
            Object.Destroy(go, 3f);
            return go;
        }
    }
}
