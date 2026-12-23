using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace HJH.EditorTools.Map
{
    public static class CrystalRoomRetouch
    {
        private const string Src = "Assets/Members/HJH/01.Scene/Map_Crystal_Normal_D.unity";
        private const string Dst = "Assets/Members/HJH/Test/Scenes/Map_Crystal_D_Retouch.unity";
        private const string Theme2 = "Assets/Members/HJH/05.Data/Theme2/";
        private const string Crystal = Theme2 + "Crystal/";
        private const string Dir = Theme2 + "Retouch/";
        private static readonly Vector2 Pool = new Vector2(47f, 32f);
        private const float PoolR = 5f;
        private static readonly Vector2 Landmark = new Vector2(52.2f, 36.8f);

        private static CrystalMapSpec s;
        private static Random rng;
        private static readonly List<(Vector2 p, float r)> blocked = new List<(Vector2, float)>();

        [MenuItem("HJH/맵/2테마/D맵 방 리터칭 샘플 만들기 (사본)")]
        private static void Run()
        {
            if (Application.isPlaying) { Debug.LogError("[Retouch] 플레이 중에는 실행할 수 없습니다."); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[Retouch] 열린 씬에 저장 안 된 변경이 있어 중단합니다."); return; }

            string original = SceneManager.GetActiveScene().path;
            s = CrystalMaps.D();
            rng = new Random(77);
            blocked.Clear();

            if (File.Exists(Dst))
            {
                string backup = "Assets/Members/HJH/_RemovedBackup/" + System.DateTime.Now.ToString("yyyy-MM-dd") + "_D_Retouch/";
                Directory.CreateDirectory(backup);
                File.Copy(Dst, backup + System.DateTime.Now.ToString("HHmmss") + ".unity.txt", true);
                AssetDatabase.DeleteAsset(Dst);
            }
            if (!AssetDatabase.CopyAsset(Src, Dst)) { Debug.LogError("[Retouch] 씬 복사 실패"); return; }
            var scene = EditorSceneManager.OpenScene(Dst, OpenSceneMode.Single);
            Transform root = null;
            foreach (var g in scene.GetRootGameObjects()) if (g.name == "Map_Crystal_Normal_D") root = g.transform;
            if (root == null) { Debug.LogError("[Retouch] 맵 루트를 못 찾음"); return; }

            var old = root.Find("Retouch");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("Retouch").transform;
            group.SetParent(root, false);

            var violet = CrystalMat("M_Facet_Violet", new Color(0.56f, 0.5f, 0.86f), new Color(0.13f, 0.1f, 0.34f), new Color(0.42f, 0.14f, 0.85f), 0.8f);
            var slate = CrystalMat("M_Facet_Slate", new Color(0.4f, 0.4f, 0.62f), new Color(0.1f, 0.1f, 0.24f), new Color(0.3f, 0.14f, 0.6f), 0.35f);
            var cyan = CrystalMat("M_Facet_Cyan", new Color(0.3f, 0.74f, 0.86f), new Color(0.05f, 0.2f, 0.4f), new Color(0.1f, 0.75f, 0.95f), 1.1f);

            var crystals = root.Find("Crystals");
            Recolor(crystals, violet, slate, cyan);
            Lights(root, group);
            Water(root);
            PlaceLandmark(group, cyan, violet);
            CollectBlocked(root);
            Decals(root, group);
            Flora(group, crystals);
            Sprouts(group, violet, cyan);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(original) && original != Dst) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
            Debug.Log("[Retouch] 완료: " + Dst);
        }

        private static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        private static Vector3 V3(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);

        private static float FloorD(Vector2 p)
        {
            float d = s.Shapes[0].D(p);
            for (int i = 1; i < s.Shapes.Length; i++)
            {
                float b = s.Shapes[i].D(p), k = s.Shapes[i].K;
                float h = Mathf.Clamp01(0.5f + 0.5f * (b - d) / k);
                d = Mathf.Lerp(b, d, h) - k * h * (1 - h);
            }
            return d;
        }

        private static bool InRoom(Vector2 p, float grow = 0f)
        {
            var q = new Vector2((p.x - 40f) / (22f + grow), (p.y - 40f) / (17f + grow));
            return q.sqrMagnitude < 1f || (p - new Vector2(20f, 38f)).magnitude < 9f + grow;
        }

        private static float RouteDist(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < s.Route.Length - 1; i++)
            {
                var a = s.Route[i]; var ab = s.Route[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - a - ab * t).magnitude);
            }
            return best;
        }

        internal static Material Mat(string name, string shader)
        {
            string path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        internal static Material CrystalMat(string name, Color body, Color deep, Color glow, float glowStrength)
        {
            var m = Mat(name, "HJH/Theme2/CrystalFacet");
            m.SetColor("_BodyColor", body);
            m.SetColor("_DeepColor", deep);
            m.SetColor("_GlowColor", glow);
            m.SetColor("_RimColor", Color.Lerp(body, glow, 0.4f));
            m.SetColor("_EdgeColor", Color.Lerp(body, Color.white, 0.5f));
            m.SetFloat("_GlowStrength", glowStrength);
            m.SetFloat("_GlowHeight", 3.2f);
            m.SetFloat("_RimStrength", 0.2f);
            m.SetFloat("_EdgeStrength", 0.35f);
            m.SetFloat("_InnerStrength", 0.35f);
            m.SetFloat("_SpecStrength", 0.12f);
            m.SetFloat("_Lift", 0.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static void SetMat(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].shader.name.StartsWith("HJH/Theme2/Crystal")) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        private static void Recolor(Transform crystals, Material violet, Material slate, Material cyan)
        {
            foreach (Transform c in crystals)
            {
                var p = XZ(c.position);
                if (!InRoom(p, 5f) || (p - s.EndCrystal).magnitude < 6f) continue;
                bool nearPool = (p - Pool).magnitude < PoolR + 4f;
                SetMat(c.gameObject, nearPool ? cyan : c.name.Contains("Glow") ? violet : slate);
            }
            foreach (var r in crystals.parent.Find("Mine").GetComponentsInChildren<Renderer>())
                SetMat(r.gameObject, violet);
        }

        internal static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("RetouchLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            return l;
        }

        private static void Lights(Transform root, Transform group)
        {
            var pools = root.Find("MoodPools");
            for (int i = pools.childCount - 1; i >= 0; i--)
            {
                var l = pools.GetChild(i).GetComponent<Light>();
                if (InRoom(XZ(l.transform.position))) Object.DestroyImmediate(l.gameObject);
            }
            foreach (Transform t in root.Find("Lights"))
            {
                var l = t.GetComponent<Light>();
                if (l == null || !InRoom(XZ(t.position), 3f) || l.color.r > 0.9f || l.color.g > 0.85f) continue;
                l.color = new Color(0.58f, 0.5f, 1f);
                l.intensity = Mathf.Min(l.intensity, 3f);
            }

            var oldLamps = new List<Transform>();
            foreach (Transform t in root.Find("Mine")) if (t.name == "MineLamp" && InRoom(XZ(t.position), 2f)) oldLamps.Add(t);
            foreach (var t in oldLamps)
            {
                Prop("Prop_Lantern", group, XZ(t.position), t.eulerAngles.y, 1.1f, null);
                Object.DestroyImmediate(t.gameObject);
            }
            foreach (var (p, yaw) in new[] { (new Vector2(27.5f, 31.5f), 40f), (new Vector2(41.2f, 27.2f), 130f), (new Vector2(43.5f, 50.5f), 250f) })
            {
                var g = Prop("Prop_Lantern", group, p, yaw, 1.25f, null);
                PointLight(group, g.transform.TransformPoint(new Vector3(0.95f, 1.35f, 0)), new Color(1f, 0.58f, 0.24f), 9f, 9f);
            }
        }

        private static void Water(Transform root)
        {
            var m = Mat("M_CavePool", "HJH/Theme2/CavePool");
            m.SetVector("_Center", new Vector4(Pool.x, Pool.y, 4.67f, 0));
            EditorUtility.SetDirty(m);
            root.Find("Water_0").GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        private static GameObject Spawn(string name, Transform parent, Vector2 p, float y, Vector3 euler, float scale, Material m)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Crystal + name + ".prefab"), parent);
            go.transform.SetPositionAndRotation(V3(p, y), Quaternion.Euler(euler));
            go.transform.localScale = Vector3.one * scale;
            if (m != null) SetMat(go, m);
            return go;
        }

        private static void PlaceLandmark(Transform group, Material cyan, Material violet)
        {
            var g = new GameObject("PoolLandmark").transform;
            g.SetParent(group, false);
            g.position = V3(Landmark);
            Prop("Crystal_Landmark", g, Landmark, 200f, 1.2f, cyan);
            var cap = g.gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 2.5f, 0); cap.radius = 1.9f; cap.height = 6f;
            var ob = g.gameObject.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Capsule;
            ob.center = new Vector3(0, 1f, 0); ob.radius = 2.1f; ob.height = 3f;
            ob.carving = true;
            PointLight(g, V3(Landmark + new Vector2(-2.2f, -2.2f), 2.4f), new Color(0.25f, 0.85f, 1f), 11f, 9f);
        }

        private static void CollectBlocked(Transform root)
        {
            foreach (Transform c in root.Find("Mine"))
            {
                var rs = c.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                blocked.Add((XZ(b.center), Mathf.Min(1.7f, Mathf.Max(b.extents.x, b.extents.z)) + 0.15f));
            }
            foreach (var sh in s.Shrines) blocked.Add((sh.p, 2.6f));
            foreach (var sp in s.Spawners) foreach (var p in sp.Points) blocked.Add((p, 1.2f));
            blocked.Add((s.Portal, 4f));
            blocked.Add((s.Altar, 2.5f));
        }

        private static bool Open(Vector2 p, float extra = 0f)
        {
            if (FloorD(p) > -0.15f || (p - Pool).magnitude < PoolR + 0.05f) return false;
            foreach (var (c, r) in blocked) if ((c - p).magnitude < r + extra) return false;
            return true;
        }

        private static DecalProjector Decal(GameObject template, Transform parent, string name, Material m, Vector2 p, float yaw, float w, float h, float fade)
        {
            var d = Object.Instantiate(template, parent);
            d.name = name;
            d.SetActive(true);
            d.transform.SetPositionAndRotation(V3(p, 0.3f), Quaternion.Euler(90, yaw, 0));
            var pr = d.GetComponent<DecalProjector>();
            pr.material = m;
            pr.size = new Vector3(w, h, pr.size.z);
            pr.fadeFactor = fade;
            return pr;
        }

        private static void Decals(Transform root, Transform group)
        {
            var decals = root.Find("FloorDecals");
            var template = Object.Instantiate(decals.Find("Decal_Crack").gameObject);
            for (int i = decals.childCount - 1; i >= 0; i--)
                if (InRoom(XZ(decals.GetChild(i).position), 2f)) Object.DestroyImmediate(decals.GetChild(i).gameObject);

            var g = new GameObject("Decals").transform;
            g.SetParent(group, false);
            Material Load(string p) => AssetDatabase.LoadAssetAtPath<Material>(Theme2 + p);
            var glow = Load("RockSample/M_Crack_Glow.mat");
            var vein = Load("Crystal/Decals/M_Vein.mat");
            var cyan = Load("Abyss/M_Vein_Cyan.mat");
            var cracks = new[] { Load("Crystal/Decals/M_Crack_A.mat"), Load("Crystal/Decals/M_Crack_B.mat"), Load("Crystal/Decals/M_Crack_C.mat") };

            foreach (var c in s.Cover)
            {
                float a0 = R(0, 360);
                for (int i = 0; i < 4; i++)
                {
                    float a = a0 + i * 90f + R(-20, 20);
                    var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    Decal(template, g, "Crack", cracks[i % 3], c + dir * R(2.2f, 2.9f), 90f - a, R(3.6f, 4.8f), R(3.6f, 4.8f), 0.9f);
                    if (i % 2 == 0) Decal(template, g, "Vein", vein, c + dir * 2.3f, 90f - a, 2.8f, 4f, 0.8f);
                }
                Decal(template, g, "Glow", glow, c, a0, 6.5f, 6.5f, 0.55f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = 185f + i * 34f;
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                Decal(template, g, "CyanVein", cyan, Pool + dir * (PoolR + 1.5f), 90f - a, 3.2f, 3.2f, 0.75f);
            }
            Decal(template, g, "CyanVein", cyan, Landmark + new Vector2(-2f, 2.2f), 20f, 4f, 4f, 0.8f);

            var mossV = MossMat("Moss_Violet", new Color(0.17f, 0.15f, 0.29f), new Color(0.33f, 0.28f, 0.46f), 3.1f);
            var mossC = MossMat("Moss_Cyan", new Color(0.09f, 0.2f, 0.29f), new Color(0.15f, 0.4f, 0.44f), 8.4f);
            var placed = new List<Vector2>();
            for (int i = 0; i < 6000 && placed.Count < 46; i++)
            {
                var p = new Vector2(R(10, 64), R(20, 60));
                if (!InRoom(p, 1f) || Cover(p) < 0.55f) continue;
                bool ok = (p - Pool).magnitude > PoolR + 0.8f && FloorD(p) < -0.8f && RouteDist(p) > 3.5f;
                foreach (var o in placed) if ((o - p).sqrMagnitude < 7f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(p);
                float w = R(4f, 7f);
                Decal(template, g, "Moss", (p - Pool).magnitude < 9.5f ? mossC : mossV, p, R(0, 360), w, w * R(0.7f, 1f), R(0.75f, 0.95f));
            }
            Object.DestroyImmediate(template);
        }

        internal static Material MossMat(string name, Color dark, Color light, float seed)
        {
            string tex = Dir + "T_" + name + ".png";
            const int n = 512;
            var img = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                float big = Mathf.PerlinNoise(u * 2.2f + seed + 9, v * 2.2f + seed + 5);
                float fine = Mathf.PerlinNoise(u * 11f + seed + 40, v * 11f + seed + 20);
                float leaf = Mathf.PerlinNoise(u * 30f + seed + 70, v * 30f + seed + 60);
                float body = 1f - Mathf.Sqrt(u * u + v * v) + (big - 0.5f) * 0.9f + (fine - 0.5f) * 0.35f + (leaf - 0.5f) * 0.18f;
                float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.22f, 0.3f, body)) * Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 12f);
                float tone = leaf * 0.55f + fine * 0.45f;
                var c = Color.Lerp(dark, light, tone > 0.58f ? 1f : tone > 0.45f ? 0.45f : 0f);
                px[y * n + x] = new Color(c.r, c.g, c.b, a);
            }
            img.SetPixels(px);
            File.WriteAllBytes(tex, img.EncodeToPNG());
            Object.DestroyImmediate(img);
            AssetDatabase.ImportAsset(tex, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(tex);
            if (imp.wrapMode != TextureWrapMode.Clamp || !imp.alphaIsTransparency)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            string path = Dir + "M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                AssetDatabase.CopyAsset(Crystal + "Decals/M_Crack_A.mat", path);
                m = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            m.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            if (m.HasProperty("Normal_Map")) m.SetTexture("Normal_Map", null);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static float Cover(Vector2 p)
        {
            float clump = Mathf.PerlinNoise(p.x * 0.17f + 5.3f, p.y * 0.17f + 21.7f);
            float wall = Mathf.InverseLerp(-5.5f, -0.6f, FloorD(p)) * Mathf.InverseLerp(0.3f, 0.62f, clump) * 1.25f;
            float rim = Mathf.InverseLerp(3.4f, 0.3f, (p - Pool).magnitude - PoolR) * Mathf.InverseLerp(0.28f, 0.55f, clump) * 1.2f;
            float mark = Mathf.InverseLerp(5f, 1.5f, (p - Landmark).magnitude) * 1.1f;
            float cov = 0f;
            foreach (var c in s.Cover) cov = Mathf.Max(cov, Mathf.InverseLerp(4.2f, 1.6f, (p - c).magnitude) * Mathf.InverseLerp(0.2f, 0.7f, Mathf.PerlinNoise(p.x * 0.5f, p.y * 0.5f)));
            float v = Mathf.Max(Mathf.Max(wall, rim), Mathf.Max(mark, cov));
            return v * Mathf.InverseLerp(2.2f, 4f, RouteDist(p));
        }

        private sealed class Batch
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        private sealed class Source
        {
            public Vector3[] V, N; public Color[] C; public Vector2[] UV; public int[] T; public int Count;
        }

        private static readonly Dictionary<string, Source> sources = new Dictionary<string, Source>();

        internal static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Models/" + name + ".fbx");

        private static Source Load(string name)
        {
            if (sources.TryGetValue(name, out var s0)) return s0;
            var mf = Model(name).GetComponentInChildren<MeshFilter>();
            var m = mf.sharedMesh;
            var local = mf.transform.localToWorldMatrix;
            var src = new Source { V = m.vertices, N = m.normals, C = m.colors, UV = m.uv, T = m.triangles };
            for (int i = 0; i < src.V.Length; i++) { src.V[i] = local.MultiplyPoint3x4(src.V[i]); src.N[i] = local.MultiplyVector(src.N[i]).normalized; }
            return sources[name] = src;
        }

        private static void Append(Batch b, string name, Vector2 p, float scale, float hue)
        {
            var src = Load(name);
            src.Count++;
            bool leafy = !name.Contains("Shroom");
            var rot = Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6));
            float tone = R(-0.2f, 0.2f);
            int v0 = b.V.Count;
            for (int i = 0; i < src.V.Length; i++)
            {
                b.V.Add(V3(p) + rot * src.V[i] * scale);
                var n = rot * src.N[i];
                if (leafy && n.y < 0) n = -n;
                b.N.Add(leafy ? Vector3.Lerp(n, Vector3.up, 0.45f).normalized : n);
                var c = src.C[i];
                b.C.Add(new Color(c.r, Mathf.Clamp01(c.g + tone), c.b, hue));
                b.UV.Add(src.UV[i]);
            }
            foreach (var t in src.T) b.T.Add(v0 + t);
        }

        private static float Hue(Vector2 p) => Mathf.Clamp01(Mathf.InverseLerp(11f, 6.5f, (p - Pool).magnitude) + R(-0.12f, 0.12f));

        private static void Flora(Transform group, Transform crystals)
        {
            var mat = Mat("M_CaveFlora", "HJH/Theme2/CaveFlora");
            EditorUtility.SetDirty(mat);
            sources.Clear();
            var cells = new Dictionary<Vector2Int, Batch>();
            var taken = new List<(Vector2 p, float r)>();
            Batch At(Vector2 p)
            {
                var key = new Vector2Int(Mathf.FloorToInt(p.x / 14f), Mathf.FloorToInt(p.y / 14f));
                if (!cells.TryGetValue(key, out var b)) cells[key] = b = new Batch();
                return b;
            }
            bool Free(Vector2 p, float r) { foreach (var o in taken) if ((o.p - p).sqrMagnitude < (o.r + r) * (o.r + r)) return false; return true; }
            void Scatter(int count, float minCover, float radius, float smin, float smax, System.Func<Vector2, string> pick)
            {
                for (int i = 0, n = 0; i < count * 60 && n < count; i++)
                {
                    var p = new Vector2(R(8, 66), R(18, 62));
                    if (!InRoom(p, 1.5f) || !Open(p, radius * 0.4f) || Cover(p) < minCover || !Free(p, radius)) continue;
                    float scale = R(smin, smax);
                    Append(At(p), pick(p), p, scale, Hue(p));
                    taken.Add((p, radius));
                    n++;
                }
            }

            Scatter(9, 0.75f, 0.6f, 1.15f, 1.7f, p => "Flora_ShroomTall");
            Scatter(11, 0.65f, 0.55f, 0.95f, 1.45f, p => "Flora_ShroomFlat");
            Scatter(20, 0.6f, 0.45f, 0.9f, 1.3f, p => "Flora_Bud");
            Scatter(210, 0.5f, 0.33f, 0.85f, 1.35f, p =>
            {
                float pool = (p - Pool).magnitude - PoolR, k = Mathf.PerlinNoise(p.x * 0.28f + 8f, p.y * 0.28f + 3f);
                if (pool < 2.2f) return k > 0.45f ? "Flora_Grass" : "Flora_Fern";
                return k > 0.55f ? "Flora_Fern" : k > 0.4f ? "Flora_Grass" : "Flora_Bush";
            });
            Scatter(90, 0.42f, 0.2f, 0.4f, 0.65f, p => rng.NextDouble() < 0.6 ? "Flora_Bush" : "Flora_Grass");

            var g = new GameObject("Flora").transform;
            g.SetParent(group, false);
            string asset = Dir + "Flora_D.asset";
            AssetDatabase.DeleteAsset(asset);
            bool first = true; int tris = 0;
            foreach (var kv in cells)
            {
                var mesh = new Mesh { name = "Flora_" + kv.Key.x + "_" + kv.Key.y, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.V); mesh.SetNormals(kv.Value.N); mesh.SetColors(kv.Value.C); mesh.SetUVs(0, kv.Value.UV); mesh.SetTriangles(kv.Value.T, 0);
                mesh.RecalculateBounds();
                tris += kv.Value.T.Count / 3;
                if (first) { AssetDatabase.CreateAsset(mesh, asset); first = false; } else AssetDatabase.AddObjectToAsset(mesh, asset);
                var go = new GameObject(mesh.name);
                go.transform.SetParent(g, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            string log = "";
            foreach (var kv in sources) log += $" {kv.Key}={kv.Value.Count}";
            Debug.Log($"[Retouch] 식물 {tris} tris, 메시 {cells.Count}개:{log}");
        }

        private static GameObject Prop(string name, Transform parent, Vector2 p, float yaw, float scale, Material crystal)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Model(name), parent);
            go.transform.SetPositionAndRotation(V3(p), Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            Material Named(string n) => n.Contains("Crystal") ? crystal
                : n.Contains("LampGlow") ? AssetDatabase.LoadAssetAtPath<Material>(Theme2 + "Abyss/M_MineLamp_Glow.mat")
                : AssetDatabase.LoadAssetAtPath<Material>(Crystal + (n.Contains("Wood") ? "M_Cave_Wood" : n.Contains("Metal") ? "M_Cave_Metal" : "M_Cave_Rock") + ".mat");
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Named(mats[i] != null ? mats[i].name : "Rock");
                r.sharedMaterials = mats;
            }
            return go;
        }

        private static void Sprouts(Transform group, Material violet, Material cyan)
        {
            var g = new GameObject("Sprouts").transform;
            g.SetParent(group, false);
            var placed = new List<Vector2>();
            for (int i = 0; i < 5000 && placed.Count < 22; i++)
            {
                var p = new Vector2(R(10, 64), R(20, 60));
                if (!InRoom(p) || !Open(p, 0.5f) || Cover(p) < 0.7f) continue;
                bool ok = true;
                foreach (var o in placed) if ((o - p).sqrMagnitude < 9f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(p);
                Spawn("Crystal_Shards", g, p, -0.08f, new Vector3(R(-8, 8), R(0, 360), R(-8, 8)), R(0.45f, 0.95f), (p - Pool).magnitude < 10f ? cyan : violet);
            }
        }
    }
}
