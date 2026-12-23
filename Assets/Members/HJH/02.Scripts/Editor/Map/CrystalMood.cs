using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HJH.EditorTools.Map
{
    public static class CrystalMood
    {
        private const string Dir = "Assets/Members/HJH/05.Data/Theme2/Mood/";
        private const string Theme2 = "Assets/Members/HJH/05.Data/Theme2/";
        private static readonly Color Amber = new Color(1f, 0.6f, 0.26f);
        private static readonly Color CoolCrystal = new Color(0.6f, 0.72f, 1f);

        public static void Apply(CrystalMapSpec s, Transform root, Terrain terrain)
        {
            Directory.CreateDirectory(Dir);
            Grade(root);
            Ambient(root);
            Palette(root, terrain);
            RestoreDust(terrain);
            Pools(s, root);
        }

        public static bool ApplyToScene(CrystalMapSpec s)
        {
            if (Application.isPlaying) { Debug.LogError("[CrystalMood] 플레이 중에는 실행할 수 없습니다."); return false; }
            if (SceneManager.GetActiveScene().isDirty) { Debug.LogError("[CrystalMood] 열린 씬에 저장 안 된 변경이 있어 중단합니다."); return false; }
            string path = "Assets/Members/HJH/01.Scene/Map_Crystal_Normal_" + s.Id + ".unity";
            if (!File.Exists(path)) { Debug.LogWarning("[CrystalMood] 씬 없음: " + path); return false; }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Transform root = null;
            foreach (var g in scene.GetRootGameObjects()) if (g.name == "Map_Crystal_Normal_" + s.Id) root = g.transform;
            var terrain = root != null ? root.Find("Terrain")?.GetComponent<Terrain>() : null;
            if (terrain == null) { Debug.LogError("[CrystalMood] 루트/지형을 못 찾음: " + path); return false; }
            var old = root.Find("MoodPools");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Apply(s, root, terrain);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CrystalMood] 적용: " + path);
            return true;
        }

        private static T CopyOnce<T>(string src, string dst) where T : Object
        {
            if (AssetDatabase.LoadAssetAtPath<T>(dst) == null) AssetDatabase.CopyAsset(src, dst);
            return AssetDatabase.LoadAssetAtPath<T>(dst);
        }

        private static void Grade(Transform root)
        {
            var vol = root.Find("Global Volume")?.GetComponent<Volume>();
            if (vol == null) return;
            var vp = CopyOnce<VolumeProfile>(Theme2 + "Crystal/VP_Crystal.asset", Dir + "VP_Crystal_Mood.asset");

            var split = Get<SplitToning>(vp);
            split.shadows.Override(new Color(0.44f, 0.5f, 0.72f));
            split.highlights.Override(new Color(1f, 0.84f, 0.64f));
            split.balance.Override(0f);

            var ca = Get<ColorAdjustments>(vp);
            ca.colorFilter.Override(new Color(0.85f, 0.85f, 0.9f));
            ca.saturation.Override(10f);
            ca.hueShift.Override(0f);

            var lgg = Get<LiftGammaGain>(vp);
            lgg.lift.Override(new Vector4(1f, 1f, 1f, 0f));
            lgg.active = false;

            var vig = Get<Vignette>(vp);
            vig.color.Override(new Color(0.02f, 0.03f, 0.09f));
            vig.intensity.Override(0.38f);

            EditorUtility.SetDirty(vp);
            AssetDatabase.SaveAssets();
            vol.sharedProfile = vp;
        }

        private static T Get<T>(VolumeProfile vp) where T : VolumeComponent
        {
            if (vp.TryGet(out T c)) { c.active = true; return c; }
            c = vp.Add<T>();
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, vp);
            return c;
        }

        private static void Ambient(Transform root)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.37f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.25f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.035f, 0.05f, 0.12f);
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 110f;

            var sun = root.Find("Directional Light")?.GetComponent<Light>();
            if (sun != null) { sun.color = new Color(0.78f, 0.8f, 0.95f); sun.intensity = 1.05f; }
        }

        private static void Palette(Transform root, Terrain terrain)
        {
            var td = terrain.terrainData;
            var layers = td.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                var n = layers[i].name.Replace("_Mood", "");
                var l = CopyOnce<TerrainLayer>(Theme2 + "Crystal/" + n + ".terrainlayer", Dir + n + "_Mood.terrainlayer");
                if (l == null) continue;
                l.diffuseRemapMax = n.Contains("Dark") ? new Vector4(0.72f, 0.74f, 0.9f, 1f)
                    : n.Contains("Dust") ? new Vector4(0.92f, 0.92f, 1f, 1f)
                    : new Vector4(0.9f, 0.92f, 1.03f, 1f);
                EditorUtility.SetDirty(l);
                layers[i] = l;
            }
            td.terrainLayers = layers;
            EditorUtility.SetDirty(td);

            var abyss = root.Find("Abyss")?.GetComponent<MeshRenderer>();
            if (abyss != null)
            {
                var m = CopyOnce<Material>(Theme2 + "Abyss/M_CrystalAbyss.mat", Dir + "M_CrystalAbyss_Mood.mat");
                m.SetFloat("_Intensity", 0.5f);
                m.SetColor("_DeepColor", new Color(0.02f, 0.015f, 0.06f));
                m.SetFloat("_HotAmount", 0.08f);
                m.SetFloat("_VeinStrength", 0.6f);
                m.SetFloat("_Sparkle", 0.45f);
                m.SetColor("_MidColor", new Color(0.05f, 0.04f, 0.17f));
                m.SetColor("_VeinColor", new Color(0.42f, 0.36f, 0.95f));
                m.SetColor("_HotColor", new Color(0.1f, 0.45f, 0.7f));
                EditorUtility.SetDirty(m);
                abyss.sharedMaterial = m;
            }
            AssetDatabase.SaveAssets();
        }

        private static void Pools(CrystalMapSpec s, Transform root)
        {
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l.type != LightType.Point || !l.name.StartsWith("CrystalLight")) continue;
                if (l.color.r > 0.8f && l.color.g > 0.8f) { l.color = CoolCrystal; l.intensity = Mathf.Min(l.intensity, 4f); }
            }

            var g = new GameObject("MoodPools").transform;
            g.SetParent(root, false);
            foreach (var sp in s.Spawners)
                Pool(g, sp.C, Amber, Mathf.Clamp(sp.Radius * 1.1f, 9f, 13f), 11f, 2.4f);
            foreach (var c in s.Cover)
                Pool(g, c + new Vector2(-1.2f, -1.2f), new Color(0.35f, 0.85f, 1f), 7f, 4f, 2.2f);
        }

        private static void RestoreDust(Terrain terrain)
        {
            var td = terrain.terrainData;
            int dust = -1, slate = -1, dark = -1;
            for (int i = 0; i < td.terrainLayers.Length; i++)
            {
                var n = td.terrainLayers[i] != null ? td.terrainLayers[i].name : "";
                if (n.Contains("Dust")) dust = i; else if (n.Contains("Slate")) slate = i; else if (n.Contains("Dark")) dark = i;
            }
            if (dust < 0 || slate < 0) return;

            int res = td.alphamapResolution, layers = td.alphamapLayers;
            var a = td.GetAlphamaps(0, 0, res, res);
            var tp = terrain.transform.position; var size = td.size;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                var p = new Vector2(tp.x + (x + 0.5f) / res * size.x, tp.z + (z + 0.5f) / res * size.z);
                float sum = 0f;
                for (int l = 0; l < layers; l++) sum += a[z, x, l];
                float wDark = dark >= 0 && sum > 0f ? a[z, x, dark] / sum : 0f;
                float wDust = Mathf.Clamp01((Mathf.PerlinNoise(p.x * 0.09f + 13.7f, p.y * 0.09f + 41.3f) - 0.55f) * 3f) * (1f - wDark);
                for (int l = 0; l < layers; l++) a[z, x, l] = 0f;
                if (dark >= 0) a[z, x, dark] = wDark;
                a[z, x, dust] = wDust;
                a[z, x, slate] = Mathf.Max(0f, 1f - wDark - wDust);
            }
            td.SetAlphamaps(0, 0, a);
            EditorUtility.SetDirty(td);
        }

        private static void Pool(Transform parent, Vector2 p, Color c, float range, float intensity, float height)
        {
            var go = new GameObject("PoolLight");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(p.x, height, p.y);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }
    }
}
