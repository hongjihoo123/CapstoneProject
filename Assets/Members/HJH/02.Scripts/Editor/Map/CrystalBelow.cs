using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace HJH.EditorTools.Map
{
    public static class CrystalBelow
    {
        private const string Theme2 = "Assets/Members/HJH/05.Data/Theme2/";
        private const string Dir = Theme2 + "Below/";
        private const string Kit = Theme2 + "Wall/Kit/Prefabs/";
        private const float Floor = CrystalMapBuild.Bottom + 0.8f;
        private static CrystalMapSpec s;
        private static Transform root, group;
        private static Random rng;
        private static Func<Vector2, float> bed;
        private static Material facet;

        [MenuItem("HJH/맵/2테마/절벽 아래/A 채굴장")] private static void A() => Run(CrystalMaps.A(), MapA);
        [MenuItem("HJH/맵/2테마/절벽 아래/B 수정 균열")] private static void B() => Run(CrystalMaps.B(), MapB);
        [MenuItem("HJH/맵/2테마/절벽 아래/C 거대 수정")] private static void C() => Run(CrystalMaps.C(), MapC);
        [MenuItem("HJH/맵/2테마/절벽 아래/D 아래 정원")] private static void D() => Run(CrystalMaps.D(), MapD);
        [MenuItem("HJH/맵/2테마/절벽 아래/E 지하수 폭포")] private static void E() => Run(CrystalMaps.E(), MapE);
        [MenuItem("HJH/맵/2테마/절벽 아래/F 안개")] private static void F() => Run(CrystalMaps.F(), MapF);
        [MenuItem("HJH/맵/2테마/절벽 아래/A~F 전부")] private static void All() { A(); B(); C(); D(); E(); F(); }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Color Rgb(float r, float g, float b) => new Color(r, g, b);
        private static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private static readonly Vector2 Up = new Vector2(0.7071f, 0.7071f);
        private static Vector3 V3(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        private static void Run(CrystalMapSpec spec, Action build)
        {
            if (Application.isPlaying) { Debug.LogError("[Dress] 플레이 중에는 실행할 수 없습니다."); return; }
            string path = "Assets/Members/HJH/01.Scene/Map_Crystal_Normal_" + spec.Id + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool open = scene.isLoaded;
            if (open && scene.isDirty) { Debug.LogError("[Dress] 저장 안 된 변경이 있어 건너뜀: " + path); return; }
            Directory.CreateDirectory(Dir);
            if (!open) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                s = spec;
                CrystalDressing.Bind(spec);
                rng = new Random(spec.Seed + 5);
                root = scene.GetRootGameObjects().First(g => g.name == "Map_Crystal_Normal_" + s.Id).transform;
                var old = root.Find("Below");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                group = new GameObject("Below").transform;
                group.SetParent(root, false);
                facet = AssetDatabase.LoadAssetAtPath<Material>(DressKit.Dir + "M_Facet_" + s.Id + ".mat");
                build();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Dress] {s.Id}: 절벽 아래 오브젝트 {group.GetComponentsInChildren<Renderer>().Length}개");
            }
            finally { if (!open) EditorSceneManager.CloseScene(scene, true); }
        }

        private static Material Mat(string name, string shader)
        {
            string path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static float Noise(Vector2 p, float f, float seed) => Mathf.PerlinNoise(p.x * f + seed, p.y * f + seed * 1.7f);
        private static float Out(Vector2 p) => CrystalDressing.FloorD(p);

        private static MeshRenderer MeshObject(string name, List<Vector3> v, List<int> t, Material m, List<Vector2> uv = null)
        {
            var mesh = new Mesh { name = name + "_" + s.Id, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); if (uv != null) mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = Dir + name + "_" + s.Id + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static void Bed(Color rock, Color strata, Color deep, float top, float bottom, Func<Vector2, float> height, Color glow = default, float glowTop = -100f, float glowBottom = -101f)
        {
            root.Find("Abyss").GetComponent<MeshRenderer>().enabled = false;
            var raw = height; height = p => Mathf.Max(raw(p), Floor);
            bed = height;
            var m = Mat("M_Below_" + s.Id, "HJH/Theme2/CaveBelow");
            m.SetColor("_Color", rock); m.SetColor("_StrataColor", strata); m.SetColor("_DeepColor", deep);
            m.SetFloat("_FadeTop", top); m.SetFloat("_FadeBottom", bottom);
            m.SetColor("_GlowColor", glow); m.SetFloat("_GlowTop", glowTop); m.SetFloat("_GlowBottom", glowBottom);

            const float st = 1f; const int n = 220;
            var id = new int[(n + 1) * (n + 1)];
            var v = new List<Vector3>(); var t = new List<int>();
            Vector2 P(int x, int z) => V(-55 + x * st, -55 + z * st);
            bool Keep(Vector2 p) => Out(p) < 60f && (Out(p) > -4f || CrystalDressing.HoleDepth(p) > -4f);
            int Id(int x, int z)
            {
                int k = z * (n + 1) + x;
                if (id[k] == 0) { var p = P(x, z); v.Add(V3(p, height(p))); id[k] = v.Count; }
                return id[k] - 1;
            }
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                if (!Keep(P(x, z))) continue;
                int a = Id(x, z), b = Id(x, z + 1), c = Id(x + 1, z + 1), d = Id(x + 1, z);
                t.AddRange(new[] { a, b, c, a, c, d });
            }
            MeshObject("Bed", v, t, m);
            foreach (Transform c in root.Find("Pit"))
            {
                CrystalRoomRetouch.SetMat(c.gameObject, facet);
                var p = DressKit.XZ(c.position);
                c.position = V3(p, height(p) - 0.6f);
            }
        }

        private static void Mist(float y, Color a, Color b, float scale, Vector2 flow, float soft)
        {
            var m = Mat($"M_Mist_{s.Id}_{Mathf.RoundToInt(-y)}", "HJH/Theme2/CaveMist");
            m.SetColor("_ColorA", a); m.SetColor("_ColorB", b); m.SetFloat("_Scale", scale); m.SetVector("_Flow", flow); m.SetFloat("_Soft", soft);
            var v = new List<Vector3> { new Vector3(-80, y, -80), new Vector3(-80, y, 180), new Vector3(180, y, 180), new Vector3(180, y, -80) };
            MeshObject("Mist" + Mathf.RoundToInt(-y), v, new List<int> { 0, 1, 2, 0, 2, 3 }, m);
        }

        private static GameObject Gem(string model, Vector2 p, float sink, float scale, Material m = null, float tilt = 10f, float? y = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(CrystalRoomRetouch.Model(model), group);
            go.transform.SetPositionAndRotation(V3(p, (y ?? bed(p)) - sink), Quaternion.Euler(R(-tilt, tilt), R(0, 360), R(-tilt, tilt)));
            go.transform.localScale = Vector3.one * scale;
            var stone = AssetDatabase.LoadAssetAtPath<Material>(DressKit.Dir + "M_Stone_" + s.Id + ".mat");
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(o => o != null && !o.name.Contains("Crystal") ? stone : m ?? facet).ToArray();
            return go;
        }

        private static GameObject Prefab(string path, Vector2 p, float y, float yaw, float scale, Material gem = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), group);
            go.transform.SetPositionAndRotation(V3(p, y), Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            if (gem != null) CrystalRoomRetouch.SetMat(go, gem);
            return go;
        }

        private static void Rocks(float lo, float hi, float spacing, float min, float max, Color tint)
        {
            var m = Mat("M_BelowRock_" + s.Id, "HJH/Theme2/CaveBelow");
            m.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_Below_" + s.Id + ".mat"));
            m.SetColor("_Color", tint); m.SetColor("_StrataColor", tint * 1.3f); m.SetColor("_GlowColor", Color.black);
            m.SetFloat("_FadeTop", -4f); m.SetFloat("_FadeBottom", -15f);
            foreach (var p in Around(lo, hi, spacing, Seen))
            {
                string n = new[] { "Rock_Boulder_A", "Rock_Boulder_B", "Rock_Small_A", "Rock_Small_B" }[rng.Next(4)];
                float sc = R(min, max) * (n.Contains("Small") ? 1.4f : 1f);
                var go = Prefab(Kit + n + ".prefab", p, 0f, R(0, 360), sc);
                go.transform.localScale = new Vector3(sc, sc * R(0.55f, 0.85f), sc);
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var r in rs) { b.Encapsulate(r.bounds); r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; }
                go.transform.position += Vector3.up * Mathf.Min(bed(p) + b.size.y * 0.42f - b.max.y, -3.2f - b.max.y);
            }
        }

        private static void Glow(Vector2 p, float y, Color c, float range, float intensity) => CrystalRoomRetouch.PointLight(group, V3(p, y), c, range, intensity);

        private static List<Vector2> Around(float lo, float hi, float spacing, Func<Vector2, bool> ok = null)
        {
            var pool = new List<Vector2>();
            for (float z = -25; z < 115; z += 1f)
            for (float x = -25; x < 125; x += 1f)
            {
                var p = V(x, z);
                float d = Out(p);
                if (d >= lo && d <= hi && (ok == null || ok(p))) pool.Add(p + V(R(-0.4f, 0.4f), R(-0.4f, 0.4f)));
            }
            var list = new List<Vector2>();
            while (pool.Count > 0)
            {
                var p = pool[rng.Next(pool.Count)];
                list.Add(p);
                pool.RemoveAll(q => (q - p).sqrMagnitude < spacing * spacing);
            }
            return list;
        }
        private static bool Seen(Vector2 p) => Vector2.Dot(CrystalDressing.Normal(p), Up) < 0.35f;

        private static void Tint(Color c)
        {
            var td = root.Find("Terrain").GetComponent<Terrain>().terrainData;
            var layers = td.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                string n = layers[i].name.Replace("_Mood", "").Replace("_" + s.Id, "");
                string src = Theme2 + "Mood/" + n + "_Mood.terrainlayer", dst = Dir + n + "_" + s.Id + ".terrainlayer";
                if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(src) == null) continue;
                if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(dst) == null) AssetDatabase.CopyAsset(src, dst);
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(dst);
                var o = AssetDatabase.LoadAssetAtPath<TerrainLayer>(src).diffuseRemapMax;
                l.diffuseRemapMax = new Vector4(o.x * c.r, o.y * c.g, o.z * c.b, o.w);
                EditorUtility.SetDirty(l);
                layers[i] = l;
            }
            td.terrainLayers = layers;
            EditorUtility.SetDirty(td);
        }

        private static void MapA()
        {
            var amber = Rgb(1f, 0.58f, 0.24f);
            Tint(Rgb(1.12f, 1f, 0.88f));
            Bed(Rgb(0.26f, 0.22f, 0.28f), Rgb(0.34f, 0.28f, 0.31f), Rgb(0.05f, 0.05f, 0.11f), -7f, -17f, p =>
            {
                float d = Mathf.Max(0f, Out(p)) + (Noise(p, 0.09f, 3f) - 0.5f) * 7f;
                float step = Mathf.Floor(d / 6f), f = d / 6f - step;
                return -4.6f - (step + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.78f, 1f, f))) * 1.9f - Noise(p, 0.35f, 9f) * 0.5f;
            });
            Rocks(2f, 26f, 6f, 1.6f, 3.4f, Rgb(0.36f, 0.31f, 0.38f));
            int i = 0;
            foreach (var p in Around(3.5f, 9f, 13f, Seen))
            {
                string prop = new[] { "Mine_Timber", "Mine_OrePile", "Mine_Crate", "Mine_Cart" }[i % 4];
                Prefab(Theme2 + "Crystal/" + prop + ".prefab", p, bed(p), R(0, 360), i % 4 == 0 ? 1.5f : 1.25f, facet);
                if (i++ % 2 == 0) Glow(p + V(0.6f, -0.6f), bed(p) + 2.2f, amber, 11f, 9f);
            }
            foreach (var p in Around(5f, 24f, 11f, Seen)) if (R(0, 1) < 0.6f) Gem("Crystal_Landmark", p, 0.4f, R(0.5f, 1.1f));
        }

        private static void MapB()
        {
            var pink = Rgb(0.95f, 0.4f, 0.95f);
            var gem = CrystalRoomRetouch.CrystalMat("M_Facet_B_Seam", Rgb(0.66f, 0.42f, 0.86f), Rgb(0.2f, 0.08f, 0.36f), Rgb(0.7f, 0.22f, 0.8f), 0.8f);
            Tint(Rgb(1.05f, 0.95f, 1.03f));
            float Crack(Vector2 p)
            {
                float a = Mathf.Abs(Noise(p, 0.055f, 21f) - 0.5f), b = Mathf.Abs(Noise(p, 0.085f, 47f) - 0.5f);
                return Mathf.Max(1f - a / 0.055f, 1f - b / 0.04f);
            }
            Bed(Rgb(0.22f, 0.19f, 0.28f), Rgb(0.29f, 0.24f, 0.36f), Rgb(0.06f, 0.04f, 0.12f), -8f, -20f,
                p => -5.4f - Noise(p, 0.12f, 5f) * 1.6f - Mathf.Clamp01(Out(p) * 0.03f) * 1.2f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Crack(p) * 1.4f)) * 3.6f,
                Rgb(0.36f, 0.16f, 0.58f), -8.2f, -11.2f);
            CrystalRoomRetouch.CrystalMat("M_Facet_B", Rgb(0.74f, 0.42f, 0.8f), Rgb(0.23f, 0.07f, 0.34f), Rgb(0.8f, 0.2f, 0.7f), 0.8f);
            Rocks(2f, 24f, 6.5f, 1.4f, 3f, Rgb(0.32f, 0.28f, 0.38f));
            int i = 0;
            foreach (var p in Around(3f, 20f, 9f, p => Seen(p) && Crack(p) > 0.35f))
            {
                Gem("Crystal_Landmark", p, 0.5f, R(0.5f, 1.15f), gem, 22f);
                if (i++ % 4 == 0) Glow(p, bed(p) + 3f, pink, 10f, 5f);
            }
            foreach (var h in s.Holes)
                for (float t = -h.HalfAlong + 1f; t < h.HalfAlong; t += 2.3f)
                    foreach (var sd in new[] { -1f, 1f })
                    {
                        if (s.Bridges.Any(b => b.On(h.C + h.Dir * t)) || h.HalfAcross > 5f && Mathf.Abs(t) > h.HalfAlong - 1.2f) continue;
                        var p = h.C + h.Dir * t + V(-h.Dir.y, h.Dir.x) * (sd * R(0.1f, 0.45f) * h.HalfAcross);
                        Gem("Crystal_Landmark", p, 0f, R(0.24f, 0.4f), gem, 25f, -2.4f);
                    }
            foreach (var h in s.Holes) Glow(h.C, -1.2f, pink, 7f, 5f);
        }

        private static void MapC()
        {
            var dress = root.Find("Dressing");
            if (dress != null)
            {
                var props = dress.Find("Props");
                for (int j = props.childCount - 1; j >= 0; j--) if (props.GetChild(j).name.Contains("Shroom")) Object.DestroyImmediate(props.GetChild(j).gameObject);
                foreach (var n in new[] { "Flora", "Lights" }) { var t = dress.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
            }
            Tint(Rgb(0.98f, 0.96f, 1.08f));
            var heart = V(39, 42);
            Bed(Rgb(0.22f, 0.21f, 0.3f), Rgb(0.28f, 0.27f, 0.38f), Rgb(0.05f, 0.05f, 0.13f), -8f, -20f,
                p => -6.4f - Noise(p, 0.1f, 13f) * 2.4f - Mathf.Clamp01((Out(p) - 4f) * 0.05f) * 2f + 3.5f * Mathf.Exp(-(p - heart).sqrMagnitude / 60f));
            Rocks(2f, 24f, 6f, 1.4f, 3f, Rgb(0.32f, 0.31f, 0.41f));
            var big = CrystalRoomRetouch.CrystalMat("M_Facet_C_Heart", Rgb(0.72f, 0.5f, 0.95f), Rgb(0.2f, 0.1f, 0.44f), Rgb(0.75f, 0.3f, 0.95f), 0.9f);
            big.SetFloat("_GlowHeight", 9f);
            Gem("Crystal_Landmark", heart, 1f, 4.2f, big, 4f);
            Gem("Crystal_Landmark", heart + V(6.5f, -7f), 0.8f, 2.2f, big, 14f);
            Gem("Crystal_Landmark", heart + V(-5f, 8.5f), 0.8f, 2.4f, big, 14f);
            Gem("Crystal_Landmark", heart + V(9f, 6f), 0.8f, 1.8f, big, 14f);
            Glow(heart + V(-5, -5), 1f, Rgb(0.8f, 0.5f, 1f), 20f, 14f);
            Glow(heart + V(5, -8), -2f, Rgb(0.6f, 0.5f, 1f), 14f, 8f);
            foreach (var p in Around(3f, 20f, 7f, p => (p - heart).magnitude > 11f && Seen(p))) Gem("Crystal_Landmark", p, 0.4f, R(0.4f, 1f), null, 16f);
        }

        private static void MapD()
        {
            Tint(Rgb(0.94f, 1.02f, 1.03f));
            Bed(Rgb(0.19f, 0.23f, 0.29f), Rgb(0.23f, 0.3f, 0.35f), Rgb(0.04f, 0.08f, 0.14f), -7f, -19f,
                p => -4.6f - Noise(p, 0.11f, 31f) * 2.2f - Mathf.Clamp01((Out(p) - 5f) * 0.04f) * 3.5f);
            Rocks(2f, 22f, 6f, 1.4f, 2.8f, Rgb(0.28f, 0.33f, 0.39f));
            var flora = AssetDatabase.LoadAssetAtPath<Material>(DressKit.Dir + "M_Flora_D.mat");
            var combine = new List<CombineInstance>();
            foreach (var c in Around(2.5f, 13f, 5.5f, Seen))
            {
                if (Noise(c, 0.13f, 71f) < 0.4f) continue;
                for (int j = 0; j < 7; j++)
                {
                    var p = c + DressKit.Polar(R(0, 360), R(0.3f, 2.6f));
                    if (Out(p) < 1.8f) continue;
                    var mf = CrystalRoomRetouch.Model(j % 3 == 0 ? "Flora_Bush" : "Flora_Fern").GetComponentInChildren<MeshFilter>();
                    combine.Add(new CombineInstance { mesh = mf.sharedMesh, transform = Matrix4x4.TRS(V3(p, bed(p) - 0.05f), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(1.5f, 2.6f)) * mf.transform.localToWorldMatrix });
                }
            }
            var mesh = new Mesh { name = "Garden_D", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine.ToArray(), true, true);
            var col = mesh.colors;
            for (int j = 0; j < col.Length; j++) col[j].a = 0.85f;
            mesh.colors = col;
            string path = Dir + "Garden_D.asset";
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject("Garden");
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = flora; r.shadowCastingMode = ShadowCastingMode.Off;
            int i = 0;
            foreach (var p in Around(3f, 12f, 11f, Seen))
            {
                if (i++ % 2 == 0) Gem("Crystal_Landmark", p, 0.3f, R(0.7f, 1.2f), AssetDatabase.LoadAssetAtPath<Material>(DressKit.Dir + "M_Facet_Cyan.mat"));
                Glow(p, bed(p) + 2.5f, Rgb(0.35f, 0.85f, 0.95f), 10f, 5f);
            }
        }

        private static void MapE()
        {
            Tint(Rgb(0.9f, 0.98f, 1.08f));
            var m = Mat("M_Fall_E", "HJH/Theme2/CaveFall");
            var dress = root.Find("Dressing");
            foreach (Transform c in root.Find("Pit")) CrystalRoomRetouch.SetMat(c.gameObject, facet);
            foreach (var h in s.Holes)
            {
                if (h.Radius > 0) continue;
                float t = 0; while (t > -h.HalfAlong && Out(h.C + h.Dir * t) < 0.35f) t -= 0.1f;
                var mouth = h.C + h.Dir * t; var outw = -h.Dir; var side = V(-h.Dir.y, h.Dir.x);
                for (int j = dress.childCount - 1; j >= 0; j--)
                {
                    var c = dress.GetChild(j);
                    if (c.name.StartsWith("Rock_Boulder") && (DressKit.XZ(c.position) - mouth).magnitude < 3f) c.gameObject.SetActive(false);
                }
                foreach (Transform c in root.Find("NearCliffs"))
                {
                    var b = c.GetComponentInChildren<Renderer>().bounds;
                    var d = DressKit.XZ(b.center) - mouth;
                    if (Mathf.Abs(Vector2.Dot(d, side)) < h.HalfAcross * 0.7f && Vector2.Dot(d, outw) > -1.6f && d.magnitude < 3.2f && b.size.y < 3f) c.gameObject.SetActive(false);
                }
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
                const int nu = 8, nv = 16; float w = h.HalfAcross - 0.3f;
                for (int y = 0; y <= nv; y++)
                for (int x = 0; x <= nu; x++)
                {
                    float f = y / (float)nv, u = x / (float)nu;
                    float reach = -1.2f + 4.2f * Mathf.Pow(f, 0.55f), drop = Mathf.Max(0f, f - 0.18f) / 0.82f;
                    var p = mouth + outw * (reach + 0.25f * Mathf.Sin(u * 9f) * f) + side * ((u * 2 - 1) * w * (1 + 0.25f * f));
                    v.Add(V3(p, -0.84f - 6.1f * Mathf.Pow(drop, 1.6f)));
                    uv.Add(V(u, f));
                    if (x == nu || y == nv) continue;
                    int k = y * (nu + 1) + x;
                    tr.AddRange(new[] { k, k + nu + 1, k + 1, k + 1, k + nu + 1, k + nu + 2 });
                }
                MeshObject("Fall" + Array.IndexOf(s.Holes, h), v, tr, m, uv);
                Glow(mouth + outw * 4f, -5f, Rgb(0.4f, 0.9f, 1f), 9f, 5f);
            }
        }

        private static void MapF()
        {
            Tint(Rgb(0.97f, 1f, 1.05f));
            Bed(Rgb(0.13f, 0.14f, 0.24f), Rgb(0.17f, 0.19f, 0.31f), Rgb(0.05f, 0.065f, 0.15f), -9f, -20f, p => -19f - Noise(p, 0.07f, 3f) * 4f);
            Mist(-10.4f, new Color(0.2f, 0.25f, 0.44f, 0.97f), new Color(0.4f, 0.48f, 0.72f, 1f), 0.035f, V(0.012f, 0.008f), 1f);
            Mist(-8.6f, new Color(0.3f, 0.36f, 0.56f, 0.1f), new Color(0.62f, 0.7f, 0.92f, 0.75f), 0.045f, V(-0.014f, 0.01f), 1.6f);
            Mist(-6.6f, new Color(0.4f, 0.46f, 0.66f, 0f), new Color(0.82f, 0.9f, 1.05f, 0.55f), 0.06f, V(0.02f, -0.012f), 1.6f);
            var stone = AssetDatabase.LoadAssetAtPath<Material>(DressKit.Dir + "M_Stone_F.mat");
            foreach (Transform c in root.Find("Pit")) c.gameObject.SetActive(false);
            foreach (var p in Around(8f, 20f, 13f, Seen))
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(CrystalRoomRetouch.Model("Ruin_Pillar"), group);
                float sc = R(2.4f, 3.4f);
                go.transform.SetPositionAndRotation(V3(p, -10f - sc * R(2.2f, 3.2f)), Quaternion.Euler(R(-7, 7), R(0, 90), R(-7, 7)));
                go.transform.localScale = Vector3.one * sc;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => stone).ToArray();
            }
        }
    }
}
