using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace HJH.EditorTools.Map
{
    public sealed class CrystalMapBuild
    {
        private const string SceneDir = "Assets/Members/HJH/01.Scene/";
        private const string SrcScene = SceneDir + "Map_Crystal_Normal.unity";
        private const string Crystal = "Assets/Members/HJH/05.Data/Theme2/Crystal/";
        private const string Kit = "Assets/Members/HJH/05.Data/Theme2/Wall/Kit/Prefabs/";
        private const string AbyssDir = "Assets/Members/HJH/05.Data/Theme2/Abyss/";
        private const string JjhMap = "Assets/Members/JJH/03_Datas/02_Prefabs/Map/";
        private const float AbyssY = -7f;
        private const float WaterY = -0.9f;
        internal const float Bottom = -11.5f;

        private readonly CrystalMapSpec s;
        private readonly Random rng;
        private readonly Vector2 farDir;
        private Vector3 terrainPos, terrainSize;
        private Material lampGlow;
        private GameObject tLight, tFill, tMotes, tCrack, tSpill, tVein;

        private string SceneName => "Map_Crystal_Normal_" + s.Id;
        private string DstScene => SceneDir + SceneName + ".unity";
        private string DstFolder => SceneDir + SceneName;

        public CrystalMapBuild(CrystalMapSpec spec)
        {
            s = spec;
            rng = new Random(spec.Seed);
            farDir = spec.FarDir.normalized;
        }

        public bool Run()
        {
            if (Application.isPlaying) { Debug.LogError("[CrystalMap] 플레이 중에는 실행할 수 없습니다."); return false; }
            var active = SceneManager.GetActiveScene();
            if (active.isDirty) { Debug.LogError("[CrystalMap] 열린 씬에 저장 안 된 변경이 있어 중단합니다: " + active.path); return false; }

            ComputeBounds();
            Directory.CreateDirectory(DstFolder);
            BackupExisting();
            if (File.Exists(DstScene)) AssetDatabase.DeleteAsset(DstScene);
            if (!AssetDatabase.CopyAsset(SrcScene, DstScene)) { Debug.LogError("[CrystalMap] 씬 복사 실패"); return false; }
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(DstScene, OpenSceneMode.Single);
            Lightmapping.lightingDataAsset = null;

            var root = FindRoot(scene, "Map_Crystal_Normal");
            root.name = SceneName;
            tLight = Detach(root.transform, "Lights", "CrystalLight");
            tFill = Detach(root.transform, "Fill", "FillLight");
            tMotes = Detach(root.transform, "Motes", "Motes");
            tCrack = Detach(root.transform, "FloorDecals", "Decal_Crack");
            tSpill = Detach(root.transform, "FloorDecals", "Decal_SeokTanJagunk");
            var veinRoot = FindRoot(scene, "VeinDecals");
            if (veinRoot != null && veinRoot.transform.childCount > 0)
            {
                tVein = veinRoot.transform.GetChild(0).gameObject;
                tVein.transform.SetParent(null, true);
            }

            var terrain = root.transform.Find("Terrain").GetComponent<Terrain>();
            var keep = new HashSet<string> { "Terrain", "Directional Light", "Global Volume" };
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                var c = root.transform.GetChild(i);
                if (!keep.Contains(c.name)) Object.DestroyImmediate(c.gameObject);
            }
            if (veinRoot != null) Object.DestroyImmediate(veinRoot);
            var probes = FindRoot(scene, "LightProbes");
            if (probes != null) Object.DestroyImmediate(probes);

            BuildTerrain(terrain);
            BuildAbyss(root.transform);
            BuildWater(root.transform);

            var walls = Group(root.transform, "Walls");
            var cliffs = Group(root.transform, "NearCliffs");
            var crystals = Group(root.transform, "Crystals");
            var pit = Group(root.transform, "Pit");
            var lights = Group(root.transform, "Lights");
            var mine = Group(root.transform, "Mine");
            var decals = Group(root.transform, "FloorDecals");
            var fx = Group(root.transform, "Motes");
            var fill = Group(root.transform, "Fill");

            PlaceEdges(walls, cliffs, crystals, lights, decals);
            PlaceHoleFaces(cliffs);
            PlacePit(pit, lights);
            var bridges = Group(root.transform, "Bridges");
            foreach (var b in s.Bridges) PlaceBridge(bridges, crystals, lights, b);
            foreach (var m in s.Mines) PlaceMine(mine, lights, m);
            PlaceLampsAndExtras(mine, lights);
            PlaceCover(crystals, lights);
            PlaceEnd(crystals, lights);
            PlaceFloorDecals(decals);
            PlaceAmbient(fx, fill);
            BuildBoundary(root.transform);

            if (s.Mood) CrystalMood.Apply(s, root.transform, terrain);

            foreach (var t in new[] { tLight, tFill, tMotes, tCrack, tSpill, tVein })
                if (t != null) Object.DestroyImmediate(t);

            PlaceGameplay(scene);
            BuildNavMesh(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CrystalMap] 완료: " + DstScene);
            return true;
        }

        private void ComputeBounds()
        {
            var r = s.Shapes[0].Bounds;
            foreach (var sh in s.Shapes)
            {
                var b = sh.Bounds;
                r = Rect.MinMaxRect(Mathf.Min(r.xMin, b.xMin), Mathf.Min(r.yMin, b.yMin), Mathf.Max(r.xMax, b.xMax), Mathf.Max(r.yMax, b.yMax));
            }
            const float m = 22f;
            terrainPos = new Vector3(Mathf.Floor(r.xMin - m), Bottom - 0.5f, Mathf.Floor(r.yMin - m));
            terrainSize = new Vector3(Mathf.Ceil(r.width + m * 2), 30f, Mathf.Ceil(r.height + m * 2));
        }

        private Vector2 Center => new Vector2(terrainPos.x + terrainSize.x * 0.5f, terrainPos.z + terrainSize.z * 0.5f);

        private void BackupExisting()
        {
            if (!File.Exists(DstScene)) return;
            var dir = "Assets/Members/HJH/_RemovedBackup/" + DateTime.Now.ToString("yyyy-MM-dd") + "_crystalMaps";
            Directory.CreateDirectory(dir);
            File.Copy(DstScene, Path.Combine(dir, SceneName + "_" + DateTime.Now.ToString("HHmmss") + ".unity.txt"), true);
        }

        private static GameObject FindRoot(Scene sc, string name)
        {
            foreach (var g in sc.GetRootGameObjects()) if (g.name == name) return g;
            return null;
        }

        private static GameObject Detach(Transform root, string group, string child)
        {
            var g = root.Find(group);
            if (g == null) return null;
            foreach (Transform c in g)
                if (c.name.StartsWith(child)) { c.SetParent(null, true); return c.gameObject; }
            return null;
        }

        private static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1 - h);
        }

        private float FloorD(Vector2 p)
        {
            float d = s.Shapes[0].D(p);
            for (int i = 1; i < s.Shapes.Length; i++) d = SmoothMin(d, s.Shapes[i].D(p), s.Shapes[i].K);
            return d;
        }

        private MapHole HoleAt(Vector2 p)
        {
            foreach (var h in s.Holes) if (h.Contains(p)) return h;
            return null;
        }

        private bool InHole(Vector2 p) => HoleAt(p) != null;
        private bool OnBridge(Vector2 p) { foreach (var b in s.Bridges) if (b.On(p)) return true; return false; }
        private bool Walkable(Vector2 p) => (FloorD(p) <= 0f && !InHole(p)) || OnBridge(p);

        private Vector2 Normal(Vector2 p)
        {
            const float e = 0.25f;
            var g = new Vector2(FloorD(p + new Vector2(e, 0)) - FloorD(p - new Vector2(e, 0)), FloorD(p + new Vector2(0, e)) - FloorD(p - new Vector2(0, e)));
            return g.sqrMagnitude < 1e-8f ? Vector2.up : g.normalized;
        }

        private float Farness(Vector2 p) => Vector2.Dot(Normal(p), farDir);
        private static readonly Vector2 CamBack = new Vector2(-0.7071f, -0.7071f);
        private float FacesCamera(Vector2 p) => Vector2.Dot(Normal(p), CamBack);
        private bool IsFar(Vector2 p) => s.Route != null ? RouteSide(p) > 0f && FacesCamera(p) < 0.55f : Farness(p) > s.FarThreshold;

        private float RouteSide(Vector2 p)
        {
            float best = float.MaxValue, side = 0f;
            for (int i = 0; i < s.Route.Length - 1; i++)
            {
                var a = s.Route[i]; var ab = s.Route[i + 1] - a; var ap = p - a;
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                float dist = (ap - ab * t).sqrMagnitude;
                if (dist >= best) continue;
                best = dist;
                side = (ab.x * ap.y - ab.y * ap.x) / ab.magnitude;
            }
            return s.FarLeft ? side : -side;
        }
        private static float Noise(Vector2 p, float sc) => Mathf.PerlinNoise(p.x * sc + 13.7f, p.y * sc + 41.3f);

        private float BackRise(Vector2 p)
        {
            foreach (var (a, b) in s.BackLines)
            {
                var ab = b - a; var ap = p - a;
                float t = Vector2.Dot(ap, ab) / ab.sqrMagnitude;
                if (t < 0f || t > 1f) continue;
                if (ab.x * ap.y - ab.y * ap.x > 0f) return 1f;
            }
            return 0f;
        }

        private float HeightAt(Vector2 p)
        {
            float d = FloorD(p);
            var hole = HoleAt(p);
            if (d <= 0f)
            {
                if (hole == null) return 0f;
                float target = hole.Water ? WaterY - 1.6f : Bottom + 0.5f;
                return Mathf.Lerp(0f, target, Mathf.SmoothStep(0, 1, hole.Depth(p) / (hole.Water ? 0.8f : 1.2f)));
            }
            float drop = Mathf.Lerp(0f, Bottom + 0.5f, Mathf.SmoothStep(0, 1, d / 1.6f));
            float rise = Mathf.Lerp(0f, 9f + Noise(p, 0.12f) * 3f, Mathf.SmoothStep(0, 1, (d - 2f) / 7f));
            float w = s.Route != null
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-2f, 2f, RouteSide(p))) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 0.45f, FacesCamera(p)))
                : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(s.FarThreshold - 0.1f, s.FarThreshold + 0.1f, Farness(p)));
            w = Mathf.Max(w, BackRise(p) * Mathf.SmoothStep(0, 1, (d - 3f) / 4f));
            return Mathf.Lerp(drop, rise, w);
        }

        private void BuildTerrain(Terrain terrain)
        {
            var src = terrain.terrainData;
            var td = new TerrainData { heightmapResolution = 513 };
            td.size = terrainSize;
            td.alphamapResolution = 512;
            td.baseMapResolution = 512;
            td.terrainLayers = src.terrainLayers;

            int hr = td.heightmapResolution;
            var h = new float[hr, hr];
            for (int z = 0; z < hr; z++)
            for (int x = 0; x < hr; x++)
            {
                var p = new Vector2(terrainPos.x + x / (float)(hr - 1) * terrainSize.x, terrainPos.z + z / (float)(hr - 1) * terrainSize.z);
                h[z, x] = Mathf.Clamp01((HeightAt(p) - terrainPos.y) / terrainSize.y);
            }
            td.SetHeights(0, 0, h);

            var layers = td.terrainLayers;
            int slate = Mathf.Max(0, IndexOf(layers, "Slate"));
            int dust = IndexOf(layers, "Dust");
            int dark = IndexOf(layers, "Dark");
            int ar = td.alphamapResolution;
            var a = new float[ar, ar, layers.Length];
            for (int z = 0; z < ar; z++)
            for (int x = 0; x < ar; x++)
            {
                var p = new Vector2(terrainPos.x + (x + 0.5f) / ar * terrainSize.x, terrainPos.z + (z + 0.5f) / ar * terrainSize.z);
                float d = FloorD(p);
                var hole = HoleAt(p);
                if (hole != null && d <= 0) d = Mathf.Max(d, 1.5f - hole.Depth(p) * 2f);
                float wDark = Mathf.Clamp01((d + 0.5f) / 2.5f);
                float wDust = dust >= 0 ? Mathf.Clamp01((Noise(p, 0.09f) - 0.55f) * 3f) * (1 - wDark) : 0f;
                float wSlate = Mathf.Max(0f, 1f - wDark - wDust);
                a[z, x, slate] += wSlate;
                if (dust >= 0) a[z, x, dust] += wDust; else a[z, x, slate] += wDust;
                if (dark >= 0) a[z, x, dark] += wDark; else a[z, x, slate] += wDark;
            }
            td.SetAlphamaps(0, 0, a);

            var path = DstFolder + "/Terrain_" + s.Id + ".asset";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(td, path);
            terrain.terrainData = td;
            var col = terrain.GetComponent<TerrainCollider>();
            if (col != null) col.terrainData = td;
            terrain.transform.position = terrainPos;
            terrain.lightmapIndex = -1;
        }

        private static int IndexOf(TerrainLayer[] layers, string key)
        {
            for (int i = 0; i < layers.Length; i++) if (layers[i] != null && layers[i].name.Contains(key)) return i;
            return -1;
        }

        private static Material LoadOrCreate(string path, string shader, Action<Material> init)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find(shader));
            init?.Invoke(mat);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private void BuildAbyss(Transform root)
        {
            var mat = LoadOrCreate(AbyssDir + "M_CrystalAbyss.mat", "HJH/Theme2/CrystalAbyss", null);
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Abyss";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(Center.x, AbyssY, Center.y);
            go.transform.localScale = new Vector3(45f, 1f, 45f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void BuildWater(Transform root)
        {
            bool any = false;
            foreach (var h in s.Holes) any |= h.Water;
            if (!any) return;
            var mat = LoadOrCreate(AbyssDir + "M_CrystalWater.mat", "HJH/Theme2/CrystalAbyss", m =>
            {
                m.SetColor("_DeepColor", new Color(0.0f, 0.05f, 0.09f));
                m.SetColor("_MidColor", new Color(0.02f, 0.28f, 0.38f));
                m.SetColor("_HotColor", new Color(0.35f, 1f, 1f));
                m.SetColor("_VeinColor", new Color(0.45f, 0.95f, 1f));
                m.SetFloat("_Scale", 0.12f);
                m.SetFloat("_Flow", 0.09f);
                m.SetFloat("_Intensity", 1.25f);
                m.SetFloat("_HotAmount", 0.3f);
                m.SetFloat("_VeinStrength", 0.9f);
                m.SetFloat("_Sparkle", 1.2f);
            });
            int idx = 0;
            foreach (var h in s.Holes)
            {
                if (!h.Water) continue;
                var verts = new List<Vector3>(); var tris = new List<int>();
                var b = h.Bounds;
                const float st = 0.5f;
                for (float z = b.yMin; z < b.yMax; z += st)
                for (float x = b.xMin; x < b.xMax; x += st)
                {
                    var c = new Vector2(x + st * 0.5f, z + st * 0.5f);
                    if (h.Depth(c) < -0.6f || FloorD(c) > 0.8f) continue;
                    int v = verts.Count;
                    verts.Add(new Vector3(x, 0, z)); verts.Add(new Vector3(x, 0, z + st));
                    verts.Add(new Vector3(x + st, 0, z + st)); verts.Add(new Vector3(x + st, 0, z));
                    tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
                }
                if (verts.Count == 0) continue;
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var meshPath = DstFolder + "/Water_" + idx + ".asset";
                if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);
                var go = new GameObject("Water_" + idx++);
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(0, WaterY, 0);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private List<Vector2> EdgePoints(float spacing, Func<Vector2, bool> accept)
        {
            var cand = new List<Vector2>();
            for (float z = terrainPos.z; z < terrainPos.z + terrainSize.z; z += 0.5f)
            for (float x = terrainPos.x; x < terrainPos.x + terrainSize.x; x += 0.5f)
            {
                var p = new Vector2(x, z);
                if (Mathf.Abs(FloorD(p)) < 0.3f && accept(p)) cand.Add(p);
            }
            for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (cand[i], cand[j]) = (cand[j], cand[i]); }
            var outp = new List<Vector2>();
            foreach (var c in cand)
            {
                bool ok = true;
                foreach (var o in outp) if ((o - c).sqrMagnitude < spacing * spacing) { ok = false; break; }
                if (ok) outp.Add(c);
            }
            return outp;
        }

        private static GameObject Spawn(string path, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[CrystalMap] 프리팹 없음: " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        private static void SnapTop(GameObject go, float top)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position += Vector3.up * (top - b.max.y);
        }

        private float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private T Pick<T>(T[] arr) => arr[rng.Next(arr.Length)];
        private static Vector3 V3(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
        private static Quaternion Face(Vector2 dir, float jitter = 0f) => Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(0, jitter, 0);
        private static Quaternion AlongX(Vector2 dir) => Quaternion.Euler(0, Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg, 0);

        private Vector2 Fix(Vector2 p, Vector2 toward, float margin = 1.2f)
        {
            for (int i = 0; i < 80; i++)
            {
                if (Walkable(p) && !OnBridge(p) && FloorD(p) < -margin && NearestHoleDepth(p) < -margin) return p;
                p = Vector2.MoveTowards(p, toward, 0.5f);
            }
            return p;
        }

        private float NearestHoleDepth(Vector2 p)
        {
            float m = float.NegativeInfinity;
            foreach (var h in s.Holes) m = Mathf.Max(m, h.Depth(p));
            return float.IsNegativeInfinity(m) ? -99f : m;
        }

        private GameObject AddLight(Transform parent, Vector3 pos, Color? color, float range, float intensity)
        {
            if (tLight == null) return null;
            var go = Object.Instantiate(tLight, parent);
            go.name = "CrystalLight";
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = LightShadows.None;
            if (color.HasValue) l.color = color.Value;
            if (range > 0) l.range = range;
            if (intensity > 0) l.intensity = intensity;
            return go;
        }

        private void PlaceEdges(Transform walls, Transform cliffs, Transform crystals, Transform lights, Transform decals)
        {
            string[] farKit = { "Cliff_Tall_A", "Cliff_Tall_B", "Cliff_Wide_Tall", "Cliff_Lean_A", "Cliff_Tall_A", "Cliff_Lean_B", "Cliff_Tall_Pillar", "Cliff_Corner_A" };
            string[] glow = { "Crystal_Cluster_A_Glow", "Crystal_Cluster_B_Glow", "Crystal_Shards_Glow" };
            string[] gray = { "Crystal_Cluster_A", "Crystal_Cluster_B", "Crystal_Shards" };

            int idx = 0;
            foreach (var p in EdgePoints(6.5f, q => IsFar(q) && !InHole(q)))
            {
                var n = Normal(p);
                float sc = R(1.15f, 1.5f);
                var name = farKit[(idx++ + rng.Next(3)) % farKit.Length];
                Spawn(Kit + name + ".prefab", walls, V3(p + n * (2.2f * sc), -0.6f), Face(-n, R(-10f, 10f)), sc);
                if (rng.NextDouble() < 0.6)
                    Spawn(Kit + Pick(new[] { "Rock_Boulder_A", "Rock_Boulder_B" }) + ".prefab", walls,
                        V3(p + n * 0.3f + new Vector2(-n.y, n.x) * R(-3f, 3f), -0.4f), Quaternion.Euler(0, R(0, 360), 0), R(0.8f, 1.3f));
                if (tSpill != null && rng.NextDouble() < 0.7)
                {
                    var d = Object.Instantiate(tSpill, decals);
                    d.name = "Decal_SeokTanJagunk";
                    d.transform.SetPositionAndRotation(V3(p - n * 1.2f, 0.3f), Quaternion.Euler(90, R(0, 360), 0));
                }
            }

            foreach (var p in EdgePoints(9f, q => IsFar(q) && !InHole(q) && (q - s.EndCrystal).magnitude > 8f))
            {
                var n = Normal(p);
                var basePos = p - n * 0.4f;
                var side = new Vector2(-n.y, n.x);
                Spawn(Crystal + Pick(glow) + ".prefab", crystals, V3(basePos, -0.2f), Quaternion.Euler(R(-8, 8), R(0, 360), R(-8, 8)), R(0.9f, 1.4f));
                Spawn(Crystal + Pick(gray) + ".prefab", crystals, V3(basePos + side * R(1.2f, 2f), -0.2f), Quaternion.Euler(0, R(0, 360), 0), R(0.6f, 1f));
                Spawn(Crystal + "Crystal_Shards.prefab", crystals, V3(basePos - side * R(1f, 2f) - n * 0.8f, -0.1f), Quaternion.Euler(0, R(0, 360), 0), R(0.6f, 0.9f));
                Spawn(Crystal + "Rubble.prefab", crystals, V3(basePos - n * 1.4f + side * R(-1f, 1f)), Quaternion.Euler(0, R(0, 360), 0), R(0.7f, 1f));
                AddLight(lights, V3(basePos - n * 0.8f, 1.8f), null, 0, 0);
            }

            foreach (var p in EdgePoints(4.3f, q => (!IsFar(q) || InHole(q)) && !(HoleAt(q)?.Water ?? false)))
            {
                var n = Normal(p);
                bool tall = rng.NextDouble() < 0.4;
                SnapTop(Spawn(Kit + (tall ? "Cliff_Tall_A" : "Cliff_Wide_Tall") + ".prefab", cliffs, V3(p + n * 1.0f, -9f), Face(n, R(-12f, 12f)), R(0.95f, 1.05f)), R(-0.35f, -0.1f));
                if (rng.NextDouble() < 0.35)
                    Spawn(Crystal + Pick(new[] { "Crystal_Shards", "Crystal_Shards_Glow" }) + ".prefab", crystals,
                        V3(p - n * 0.6f, -0.1f), Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6)), R(0.6f, 0.95f));
            }
        }

        private void PlaceHoleFaces(Transform cliffs)
        {
            foreach (var h in s.Holes)
            {
                if (h.Radius <= 0 && h.HalfAcross < 2f && !h.Water) continue;
                var pts = new List<(Vector2 p, Vector2 inward)>();
                if (h.Radius > 0)
                {
                    int n = Mathf.Max(6, Mathf.CeilToInt(2 * Mathf.PI * h.Radius / 3.4f));
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2 / n;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        pts.Add((h.C + dir * (h.Radius + 0.6f), -dir));
                    }
                }
                else
                {
                    var perp = new Vector2(-h.Dir.y, h.Dir.x);
                    foreach (float sd in new[] { -1f, 1f })
                    {
                        for (float t = -h.HalfAcross; t <= h.HalfAcross; t += 3.6f)
                            pts.Add((h.C + h.Dir * (sd * (h.HalfAlong + 0.6f)) + perp * t, -h.Dir * sd));
                        for (float t = -h.HalfAlong; t <= h.HalfAlong; t += 3.6f)
                            pts.Add((h.C + perp * (sd * (h.HalfAcross + 0.6f)) + h.Dir * t, -perp * sd));
                    }
                }
                foreach (var (p, inward) in pts)
                {
                    if (FloorD(p) > 0.5f || InHole(p)) continue;
                    float top = h.Water ? R(-0.5f, -0.3f) : R(-0.35f, -0.1f);
                    var piece = h.Water ? "Rock_Boulder_A" : "Cliff_Wide_Tall";
                    if (h.Water)
                    {
                        var go = Spawn(Kit + Pick(new[] { "Rock_Boulder_A", "Rock_Boulder_B", "Rock_Small_A" }) + ".prefab", cliffs, V3(p + inward * 0.5f, WaterY - 1f), Quaternion.Euler(0, R(0, 360), 0), R(0.7f, 1.0f));
                        SnapTop(go, top);
                    }
                    else
                        SnapTop(Spawn(Kit + piece + ".prefab", cliffs, V3(p + inward * 0.4f, -8.9f), Face(inward, R(-8f, 8f)), R(0.85f, 1f)), top);
                }
            }
        }

        private void PlacePit(Transform pit, Transform lights)
        {
            int i = 0;
            foreach (var p in EdgePoints(11f, q => !IsFar(q) && !InHole(q)))
            {
                var n = Normal(p);
                var pos = p + n * R(6f, 10f);
                if (FloorD(pos) < 3f) continue;
                bool mono = (i++ % 3) == 0;
                Spawn(Crystal + (mono ? "Crystal_Monolith_Glow" : "Crystal_Cluster_A_Glow") + ".prefab", pit,
                    V3(pos, AbyssY - R(1.5f, 3f)), Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10)), R(1.6f, 2.6f));
                if (i % 2 == 0) AddLight(lights, V3(pos, AbyssY + 1.5f), new Color(0.55f, 0.3f, 1f), 9f, 0);
            }
            foreach (var h in s.Holes)
            {
                if (h.Water || h.Radius > 0) continue;
                var perp = new Vector2(-h.Dir.y, h.Dir.x);
                foreach (float a in new[] { -1f, 1f })
                {
                    var p = h.C + perp * a * Mathf.Min(h.HalfAcross - 1f, 6f);
                    Spawn(Crystal + "Crystal_Cluster_B_Glow.prefab", pit, V3(p, AbyssY - 1.5f), Quaternion.Euler(0, R(0, 360), 0), 1.6f);
                }
                AddLight(lights, V3(h.C, AbyssY + 2.5f), new Color(0.3f, 0.9f, 1f), 8f + h.HalfAlong, 0);
            }
        }

        private void PlaceBridge(Transform parent, Transform crystals, Transform lights, MapBridge b)
        {
            var g = Group(parent, "Bridge");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Crystal + "M_Cave_Wood.mat");
            var perp = new Vector2(-b.Dir.y, b.Dir.x);
            var rot = Quaternion.LookRotation(new Vector3(b.Dir.x, 0, b.Dir.y));
            float len = b.HalfL * 2f;
            for (float t = -b.HalfL + 0.25f; t <= b.HalfL - 0.2f; t += 0.55f)
            {
                var c = b.C + b.Dir * t;
                Box(g, wood, V3(c, -0.08f), rot * Quaternion.Euler(0, Mathf.Sin(t * 7.3f) * 2.5f, 0), new Vector3(b.HalfW * 2f - 0.1f, 0.14f, 0.48f));
            }
            var posts = new List<float>();
            for (float e = -b.HalfL; e <= b.HalfL + 0.01f; e += Mathf.Max(2.5f, len / Mathf.Ceil(len / 4f))) posts.Add(e);
            foreach (float sd in new[] { -1f, 1f })
            {
                var side = perp * (sd * (b.HalfW - 0.15f));
                Box(g, wood, V3(b.C + side, -0.3f), rot, new Vector3(0.3f, 0.3f, len + 0.6f));
                Box(g, wood, V3(b.C + side, 1.0f), rot, new Vector3(0.14f, 0.14f, len));
                foreach (float e in posts) Box(g, wood, V3(b.C + side + b.Dir * e, 0.45f), rot, new Vector3(0.24f, 1.3f, 0.24f));
            }
            var deck = new GameObject("Deck");
            deck.transform.SetParent(g, false);
            deck.transform.SetPositionAndRotation(V3(b.C, -0.1f), rot);
            deck.AddComponent<BoxCollider>().size = new Vector3(b.HalfW * 2f, 0.2f, len + 1f);

            if (b.HalfL < 6f) return;
            foreach (float e in new[] { -1f, 1f })
            foreach (float sd in new[] { -1f, 1f })
            {
                var p = b.C + b.Dir * (e * (b.HalfL + 0.6f)) + perp * (sd * (b.HalfW + 1.0f));
                Spawn(Crystal + Pick(new[] { "Crystal_Cluster_A_Glow", "Crystal_Cluster_B_Glow" }) + ".prefab", crystals, V3(p, -0.2f), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)), R(0.8f, 1.1f));
            }
            foreach (float e in new[] { -1f, 1f })
                AddLight(lights, V3(b.C + b.Dir * (e * (b.HalfL + 0.6f)), 2f), null, 7f, 0);
        }

        private static GameObject Box(Transform parent, Material mat, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void PlaceMine(Transform mine, Transform lights, MapMine m)
        {
            var supportP = m.Anchor;
            for (int i = 0; i < 60 && FloorD(supportP + m.WallDir * 0.5f) < -1.2f; i++) supportP += m.WallDir * 0.5f;
            var wallN = Normal(supportP);
            Spawn(Crystal + "Mine_Support.prefab", mine, V3(supportP, -0.3f), Quaternion.Euler(0, Mathf.Atan2(wallN.x, wallN.y) * Mathf.Rad2Deg, 0), 1.25f);

            var railDir = (m.RailTarget - supportP).normalized;
            float railLen = Mathf.Min((m.RailTarget - supportP).magnitude, 18f);
            for (float t = 1.2f; t < railLen; t += 3.4f)
            {
                var p = supportP + railDir * t;
                if (!Walkable(p) || InHole(p)) break;
                Spawn(Crystal + "Mine_Rail.prefab", mine, V3(p), AlongX(railDir), 0.9f);
            }
            Spawn(Crystal + "Mine_Cart.prefab", mine, V3(supportP + railDir * 5.8f, 0.1f), AlongX(railDir), 1.15f);

            var side = new Vector2(-railDir.y, railDir.x);
            var clusterA = Fix(supportP + side * 3.6f + railDir * 1.5f, supportP + railDir * 4f, 0.8f);
            var clusterB = Fix(supportP - side * 3.4f + railDir * 2f, supportP + railDir * 4f, 0.8f);
            Spawn(Crystal + "Mine_Crate.prefab", mine, V3(clusterA), Quaternion.Euler(0, R(0, 360), 0), 1.1f);
            Spawn(Crystal + "Mine_Crate.prefab", mine, V3(clusterA, 1.0f), Quaternion.Euler(0, R(0, 360), 0), 0.75f);
            Spawn(Crystal + "Mine_Barrel.prefab", mine, V3(clusterA + side * 1.3f), Quaternion.Euler(0, R(0, 360), 0), 1.05f);
            Spawn(Crystal + "Mine_Barrel.prefab", mine, V3(clusterA + side * 1.2f + railDir * 1.1f), Quaternion.Euler(0, R(0, 360), 0), 0.95f);
            Spawn(Crystal + "Mine_OrePile.prefab", mine, V3(clusterB), Quaternion.Euler(0, R(0, 360), 0), 1.2f);
            Spawn(Crystal + "Mine_Pickaxe.prefab", mine, V3(clusterB + railDir * 1.3f, 0.05f), Quaternion.Euler(0, R(0, 360), 0), 1f);
            Spawn(Crystal + "Mine_Timber.prefab", mine, V3(clusterB - side * 1.4f + railDir * 2.5f), AlongX(railDir) * Quaternion.Euler(0, 15, 0), 1f);

            var orange = new Color(1f, 0.55f, 0.2f);
            foreach (var lp in new[] { clusterA + railDir * 0.5f, clusterB + railDir * 0.5f })
            {
                MineLamp(mine, V3(lp), R(0, 360));
                AddLight(lights, V3(lp, 1.9f), orange, 7.5f, 2.4f);
            }
        }

        private void PlaceLampsAndExtras(Transform mine, Transform lights)
        {
            var orange = new Color(1f, 0.55f, 0.2f);
            foreach (var lp in s.Lamps)
            {
                MineLamp(mine, V3(lp), R(0, 360));
                AddLight(lights, V3(lp, 1.9f), orange, 7.5f, 2.4f);
            }
            foreach (var e in s.Extras)
                Spawn(Crystal + e.Prefab + ".prefab", mine, V3(e.P), Quaternion.Euler(0, e.Yaw, 0), e.Scale);
        }

        private void MineLamp(Transform parent, Vector3 pos, float yaw)
        {
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Crystal + "M_Cave_Wood.mat");
            var metal = AssetDatabase.LoadAssetAtPath<Material>(Crystal + "M_Cave_Metal.mat");
            if (lampGlow == null)
                lampGlow = LoadOrCreate(AbyssDir + "M_MineLamp_Glow.mat", "Universal Render Pipeline/Unlit",
                    m => m.SetColor("_BaseColor", new Color(2.4f, 1.15f, 0.35f)));
            var g = new GameObject("MineLamp").transform;
            g.SetParent(parent, false);
            g.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            LocalBox(g, wood, new Vector3(0, 1.0f, 0), new Vector3(0.16f, 2.0f, 0.16f));
            LocalBox(g, wood, new Vector3(0.28f, 1.95f, 0), new Vector3(0.62f, 0.1f, 0.1f));
            LocalBox(g, metal, new Vector3(0.5f, 1.82f, 0), new Vector3(0.03f, 0.18f, 0.03f));
            LocalBox(g, metal, new Vector3(0.5f, 1.71f, 0), new Vector3(0.26f, 0.05f, 0.26f));
            LocalBox(g, lampGlow, new Vector3(0.5f, 1.56f, 0), new Vector3(0.18f, 0.24f, 0.18f));
            LocalBox(g, metal, new Vector3(0.5f, 1.42f, 0), new Vector3(0.24f, 0.05f, 0.24f));
        }

        private static void LocalBox(Transform parent, Material mat, Vector3 local, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void PlaceCover(Transform crystals, Transform lights)
        {
            foreach (var p0 in s.Cover)
            {
                var p = Fix(p0, p0, 1.5f);
                var go = Spawn(Crystal + "Crystal_Monolith_Glow.prefab", crystals, V3(p, -0.3f), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)), 1.3f);
                if (go != null)
                {
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0, 2f, 0);
                    cap.radius = 1.0f;
                    cap.height = 5f;
                }
                Spawn(Crystal + "Crystal_Shards.prefab", crystals, V3(p + new Vector2(1.3f, -0.8f), -0.1f), Quaternion.Euler(0, R(0, 360), 0), 0.8f);
                Spawn(Crystal + "Rubble.prefab", crystals, V3(p + new Vector2(-1.4f, 0.9f)), Quaternion.Euler(0, R(0, 360), 0), 0.9f);
                AddLight(lights, V3(p + new Vector2(0.8f, -1.2f), 2.2f), null, 0, 0);
            }
        }

        private void PlaceEnd(Transform crystals, Transform lights)
        {
            var cyan = AssetDatabase.LoadAssetAtPath<Material>(AbyssDir + "M_Crystal_Glow_Cyan.mat");
            if (cyan == null)
            {
                cyan = new Material(AssetDatabase.LoadAssetAtPath<Material>(Crystal + "M_Crystal_Glow.mat"));
                cyan.SetColor("_GlowColor", new Color(0.15f, 0.85f, 1f));
                cyan.SetColor("_RimColor", new Color(0.55f, 0.95f, 1f));
                cyan.SetFloat("_GlowStrength", 2.2f);
                AssetDatabase.CreateAsset(cyan, AbyssDir + "M_Crystal_Glow_Cyan.mat");
            }
            var basePos = s.EndCrystal;
            var toPortal = (s.Portal - basePos).normalized;
            var side = new Vector2(-toPortal.y, toPortal.x);
            SetMat(Spawn(Crystal + "Crystal_Monolith_Glow.prefab", crystals, V3(basePos, -0.4f), Quaternion.Euler(4, R(0, 360), -3), 2.3f), cyan);
            SetMat(Spawn(Crystal + "Crystal_Cluster_A_Glow.prefab", crystals, V3(basePos + side * 2.6f, -0.2f), Quaternion.Euler(0, R(0, 360), 0), 1.4f), cyan);
            SetMat(Spawn(Crystal + "Crystal_Shards_Glow.prefab", crystals, V3(basePos - side * 2.4f + toPortal * 0.8f, -0.1f), Quaternion.Euler(0, R(0, 360), 0), 1.1f), cyan);
            AddLight(lights, V3(basePos + toPortal * 2f, 3f), new Color(0.3f, 0.95f, 1f), 13f, 4f);
            AddLight(lights, V3(s.Portal, 1.5f), new Color(0.35f, 0.9f, 1f), 7f, 2f);
        }

        private static void SetMat(GameObject go, Material m)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        private sealed class DecalKind
        {
            public string Name; public Material[] Mats; public float Min, Max, Aspect, FadeMin, FadeMax, Weight;
        }

        private DecalKind Kind(string name, float weight, float min, float max, float aspect, float fadeMin, float fadeMax, params string[] paths)
        {
            var mats = new List<Material>();
            foreach (var p in paths) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m != null) mats.Add(m); }
            return new DecalKind { Name = name, Mats = mats.ToArray(), Weight = weight, Min = min, Max = max, Aspect = aspect, FadeMin = fadeMin, FadeMax = fadeMax };
        }

        private Material CyanVeinMaterial()
        {
            string tex = AbyssDir + "T_Vein_Cyan.png", mat = AbyssDir + "M_Vein_Cyan.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mat);
            if (m != null) return m;
            const string srcTex = "Assets/Members/HJH/05.Data/Theme2/RockSample/T_M_Crack_Glow.png";
            if (!AssetDatabase.CopyAsset(srcTex, tex)) return null;
            var img = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            img.LoadImage(File.ReadAllBytes(srcTex));
            var px = img.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float l = Mathf.Max(c.r, c.g, c.b) / 255f;
                px[i] = new Color32((byte)(40 * l), (byte)(230 * l), (byte)(255 * l), c.a);
            }
            img.SetPixels32(px);
            File.WriteAllBytes(tex, img.EncodeToPNG());
            Object.DestroyImmediate(img);
            AssetDatabase.ImportAsset(tex, ImportAssetOptions.ForceUpdate);
            m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Members/HJH/05.Data/Theme2/RockSample/M_Crack_Glow.mat"));
            m.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            AssetDatabase.CreateAsset(m, mat);
            return m;
        }

        private bool DecalSpot(Vector2 p, float margin) =>
            FloorD(p) < -margin && NearestHoleDepth(p) < -1.5f && !OnBridge(p)
            && (p - s.Start).magnitude > 3.5f && (p - s.Portal).magnitude > 3.5f;

        private void PutDecal(Transform parent, DecalKind k, Vector2 p, float? yaw = null, float sizeMul = 1f, float fadeMul = 1f)
        {
            if (tCrack == null || k.Mats.Length == 0) return;
            var d = Object.Instantiate(tCrack, parent);
            d.name = "Decal_" + k.Name;
            d.transform.SetPositionAndRotation(V3(p, 0.3f), Quaternion.Euler(90, yaw ?? R(0, 360), 0));
            var pr = d.GetComponent<DecalProjector>();
            float w = R(k.Min, k.Max) * sizeMul;
            pr.material = Pick(k.Mats);
            pr.size = new Vector3(w, w * k.Aspect * R(0.85f, 1.15f), pr.size.z);
            pr.fadeFactor = Mathf.Clamp01(R(k.FadeMin, k.FadeMax) * fadeMul);
        }

        private void PlaceFloorDecals(Transform decals)
        {
            const string D = Crystal + "Decals/", RS = "Assets/Members/HJH/05.Data/Theme2/RockSample/";
            float bias = Mathf.Clamp(s.Veins / 7f, 0.5f, 2.5f);
            var crack = Kind("Crack", 3.2f, 3.2f, 5.5f, 1f, 1f, 1f, D + "M_Crack_A.mat", D + "M_Crack_B.mat", D + "M_Crack_C.mat");
            var roots = Kind("Roots", 2.2f, 6f, 9f, 1f, 0.6f, 0.85f, RS + "M_Crack_Dark.mat", RS + "M_Crack_Dark2.mat");
            var vein = Kind("Vein", 0.8f * bias, 2.8f, 4.2f, 1.3f, 0.75f, 1f, D + "M_Vein.mat");
            var glow = Kind("Glow", 0.9f * bias, 6f, 9f, 1f, 0.6f, 0.9f, RS + "M_Crack_Glow.mat");
            var cyanMat = CyanVeinMaterial();
            var cyan = new DecalKind { Name = "CyanVein", Mats = cyanMat != null ? new[] { cyanMat } : new Material[0], Min = 3.5f, Max = 5.5f, Aspect = 1f, FadeMin = 0.7f, FadeMax = 1f };
            var field = new[] { crack, roots, vein, glow };
            float wsum = 0; foreach (var k in field) wsum += k.Weight;

            var placed = new List<Vector2>();
            bool Free(Vector2 p, float r) { foreach (var o in placed) if ((o - p).sqrMagnitude < r * r) return false; return true; }
            Vector2 RandPt() => new Vector2(R(terrainPos.x, terrainPos.x + terrainSize.x), R(terrainPos.z, terrainPos.z + terrainSize.z));

            int area = 0;
            for (float z = terrainPos.z; z < terrainPos.z + terrainSize.z; z += 2f)
            for (float x = terrainPos.x; x < terrainPos.x + terrainSize.x; x += 2f)
                if (DecalSpot(new Vector2(x, z), 1.5f)) area += 4;

            int clusters = Mathf.Clamp(area / 600, 2, 6), guard = 0;
            for (int c = 0; c < clusters && guard++ < 3000;)
            {
                var p = RandPt();
                if (!DecalSpot(p, 4f) || !Free(p, 12f)) continue;
                placed.Add(p);
                PutDecal(decals, roots, p, null, 1.15f);
                for (int i = 0, n = rng.Next(2, 4); i < n; i++)
                {
                    var q = p + new Vector2(R(-2.5f, 2.5f), R(-2.5f, 2.5f));
                    if (DecalSpot(q, 1.5f)) PutDecal(decals, crack, q);
                }
                var g = p + new Vector2(R(-1.5f, 1.5f), R(-1.5f, 1.5f));
                if (DecalSpot(g, 2f)) PutDecal(decals, rng.NextDouble() < 0.5 ? glow : vein, g);
                c++;
            }

            int target = area / 30;
            guard = 0;
            for (int i = 0; i < target && guard++ < 8000;)
            {
                var p = RandPt();
                if (!DecalSpot(p, 2f) || !Free(p, 3.2f)) continue;
                float r = R(0, wsum); var k = field[0];
                foreach (var kk in field) { if (r < kk.Weight) { k = kk; break; } r -= kk.Weight; }
                placed.Add(p);
                PutDecal(decals, k, p);
                i++;
            }

            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + R(-25f, 25f);
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                var p = s.EndCrystal + dir * R(3.5f, 5f);
                if (DecalSpot(p, 1f)) PutDecal(decals, cyan, p, -a + 90f);
            }
            foreach (var h in s.Holes)
            {
                if (!h.Water) continue;
                for (int i = 0, n = 0; i < 30 && n < 3; i++)
                {
                    var p = h.C + new Vector2(R(-1f, 1f), R(-1f, 1f)).normalized * R(3f, 7f) * (h.Radius > 0 ? 1f : 1.6f);
                    if (!DecalSpot(p, 1f)) continue;
                    PutDecal(decals, cyan, p, null, 0.8f);
                    n++;
                }
            }
        }

        private void PlaceAmbient(Transform fx, Transform fill)
        {
            foreach (var p in s.Motes)
                if (tMotes != null) { var m = Object.Instantiate(tMotes, fx); m.name = "Motes"; m.transform.position = p; }
            foreach (var p in s.Fills)
                if (tFill != null)
                {
                    var f = Object.Instantiate(tFill, fill);
                    f.name = "FillLight";
                    f.transform.position = p;
                    f.GetComponent<Light>().lightmapBakeType = LightmapBakeType.Realtime;
                }
        }

        private void BuildBoundary(Transform root)
        {
            var g = Group(root, "Boundary_Walls");
            int x0 = Mathf.FloorToInt(terrainPos.x), x1 = Mathf.CeilToInt(terrainPos.x + terrainSize.x);
            int z0 = Mathf.FloorToInt(terrainPos.z), z1 = Mathf.CeilToInt(terrainPos.z + terrainSize.z);
            int count = 0;
            for (int z = z0; z < z1; z++)
            {
                int runStart = int.MinValue;
                for (int x = x0; x <= x1; x++)
                {
                    bool wall = x < x1 && IsBoundaryCell(x, z);
                    if (wall && runStart == int.MinValue) runStart = x;
                    if (!wall && runStart != int.MinValue)
                    {
                        var w = new GameObject("Wall_" + count++);
                        w.transform.SetParent(g, false);
                        w.transform.position = new Vector3((runStart + x) * 0.5f, 3f, z + 0.5f);
                        w.AddComponent<BoxCollider>().size = new Vector3(x - runStart, 8f, 1f);
                        runStart = int.MinValue;
                    }
                }
            }
        }

        private bool IsBoundaryCell(int x, int z)
        {
            var c = new Vector2(x + 0.5f, z + 0.5f);
            if (Walkable(c)) return false;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dz != 0) && Walkable(c + new Vector2(dx, dz))) return true;
            return false;
        }

        private void PlaceGameplay(Scene scene)
        {
            var rig = FindRoot(scene, "PlayerRig");
            if (rig != null) { rig.transform.position = V3(s.Start); rig.transform.rotation = Quaternion.identity; }

            var portalP = Fix(s.Portal, s.Portal - s.PortalFace * 6f, 1.5f);
            InstantiateRoot(scene, JjhMap + "Portal.prefab", V3(portalP), Face(-s.PortalFace));
            var altarP = Fix(s.Altar, portalP, 1.5f);
            InstantiateRoot(scene, "Assets/Members/KYR/02.Prefabs/Alter/altar.prefab", V3(altarP), Face(portalP - altarP));

            foreach (var sp in s.Spawners) Spawner(scene, sp);

            var shrine = InstantiateRoot(scene, JjhMap + "Shrine_Random_Spawner.prefab", Vector3.zero, Quaternion.identity);
            if (shrine != null)
                for (int i = 0; i < s.Shrines.Length && i < shrine.transform.childCount; i++)
                {
                    var (p, face) = s.Shrines[i];
                    var fixedP = Fix(p, p + face * 6f, 1.5f);
                    shrine.transform.GetChild(i).SetPositionAndRotation(V3(fixedP), Face(face));
                }
        }

        private static GameObject InstantiateRoot(Scene scene, string path, Vector3 pos, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[CrystalMap] 프리팹 없음: " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        private void Spawner(Scene scene, MapSpawner sp)
        {
            var go = InstantiateRoot(scene, JjhMap + "TestEnemySpawner.prefab", V3(sp.C), Quaternion.identity);
            if (go == null) return;
            go.name = sp.Name;
            var comp = go.GetComponent("TestEnemySpawner") as MonoBehaviour;
            var so = new SerializedObject(comp);
            so.FindProperty("spawnCount").intValue = sp.Count;
            so.FindProperty("detectRadius").floatValue = sp.Radius;
            var arr = so.FindProperty("spawnPoints");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                if (t == null) continue;
                var p = sp.Points[i % sp.Points.Length];
                if (i >= sp.Points.Length) p += new Vector2(1.5f, 1.5f);
                t.position = V3(Fix(p, sp.C, 1.0f), 0.7f);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void BuildNavMesh(Transform root)
        {
            var go = new GameObject("NavMesh");
            go.transform.SetParent(root, false);
            var surf = go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Volume;
            surf.center = new Vector3(Center.x, 1.5f, Center.y);
            surf.size = new Vector3(terrainSize.x, 7f, terrainSize.z);
            surf.layerMask = 193;
            surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surf.minRegionArea = 2f;
            surf.BuildNavMesh();
            var path = DstFolder + "/NavMesh-NavMesh.asset";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surf.navMeshData, path);
        }
    }
}
