using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace HJH.EditorTools.Map
{
    public sealed class DressPalette
    {
        public string Id;
        public Color LeafA, LeafB, GlowA, GlowB, Stem = new Color(0.4f, 0.38f, 0.58f), Root = new Color(0.07f, 0.07f, 0.15f);
        public Color Stone = new Color(0.3f, 0.3f, 0.42f), Bark = new Color(0.2f, 0.14f, 0.2f), Cloth = new Color(0.5f, 0.36f, 0.26f);
        public Color CrystalBody = new Color(0.56f, 0.5f, 0.86f), CrystalDeep = new Color(0.13f, 0.1f, 0.34f), CrystalGlow = new Color(0.42f, 0.14f, 0.85f);
    }

    public sealed class DressKit
    {
        internal const string Dir = "Assets/Members/HJH/05.Data/Theme2/Retouch/";
        internal const string Crystal = "Assets/Members/HJH/05.Data/Theme2/Crystal/";
        private const string BackupDir = "Assets/Members/HJH/_RemovedBackup/2026-12-22_dressing/";

        private static readonly Dictionary<string, float> Solid = new Dictionary<string, float>
        {
            ["Shroom_Giant"] = 0.75f, ["Shroom_Umbrella"] = 0.55f, ["Shroom_Puff"] = 0.65f, ["Shroom_Log"] = 0.9f, ["Camp_Tent"] = 1.5f, ["Camp_Scaffold"] = 1.35f,
            ["Camp_ToolRack"] = 0.8f, ["Camp_Sacks"] = 0.8f, ["Camp_CartBroken"] = 0.9f, ["Camp_Spool"] = 0.6f, ["Camp_Sign"] = 0.25f, ["Camp_Firepit"] = 0.8f,
            ["Root_Tangle"] = 0.6f, ["Root_DeadTree"] = 0.6f, ["Root_Fulgurite"] = 0.8f, ["Root_Pods"] = 0.6f, ["Water_TubeCoral"] = 0.55f, ["Water_Dripstone"] = 1.1f, ["Water_Fossil"] = 0.75f,
            ["Ruin_Pillar"] = 0.7f, ["Ruin_PillarBroken"] = 1.1f, ["Ruin_Obelisk"] = 0.8f, ["Ruin_Brazier"] = 0.5f, ["Ruin_Urns"] = 0.65f, ["Prop_Lantern"] = 0.2f, ["Crystal_Landmark"] = 1.7f
        };
        private static readonly HashSet<string> Tall = new HashSet<string> { "Shroom_Giant", "Shroom_Umbrella", "Camp_Scaffold", "Root_DeadTree", "Ruin_Pillar", "Ruin_Obelisk", "Crystal_Landmark", "Water_Dripstone", "Root_Fulgurite" };

        public readonly DressPalette Pal;
        public readonly Random Rng;
        public readonly Transform Group;
        public readonly List<(Vector2 p, float r)> Blocked = new List<(Vector2, float)>();
        public Func<Vector2, float, bool> Ground;
        public Func<Vector2, float> Height = _ => 0f;
        public Func<Vector2, (float dist, Vector2 near)> Route;
        public float RouteGap = 2.4f;
        public Vector2 Up = new Vector2(0.7071f, 0.7071f);
        public int Missed;
        public Func<string, bool> Hidden = _ => false;

        private readonly Material flora, floraAlt, stone, bark, cloth, crystal, wood, metal;
        private readonly Dictionary<Vector2Int, Batch> cells = new Dictionary<Vector2Int, Batch>();
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        private static readonly Dictionary<string, Source> sources = new Dictionary<string, Source>();
        private readonly Transform props, lights;

        private sealed class Source { public Vector3[] V, N; public Color[] C; public Vector2[] UV; public int[] T; }
        private sealed class Batch
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        public DressKit(DressPalette pal, Transform root, int seed)
        {
            Pal = pal;
            Rng = new Random(seed);
            Group = new GameObject("Dressing").transform;
            Group.SetParent(root, false);
            props = Child("Props");
            lights = Child("Lights");
            flora = FloraMat(pal.Id, pal.LeafA, pal.LeafB, pal.GlowA, pal.GlowB);
            floraAlt = FloraMat(pal.Id + "_Alt", pal.LeafB, pal.LeafA, pal.GlowB, pal.GlowA);
            stone = RockMat("M_Stone_" + pal.Id, pal.Stone, 1.25f);
            bark = RockMat("M_Bark_" + pal.Id, pal.Bark, 1.2f);
            cloth = RockMat("M_Cloth_" + pal.Id, pal.Cloth, 1.1f);
            crystal = CrystalRoomRetouch.CrystalMat("M_Facet_" + pal.Id, pal.CrystalBody, pal.CrystalDeep, pal.CrystalGlow, 0.8f);
            wood = Lift("M_Cave_Wood", 1.7f);
            metal = Lift("M_Cave_Metal", 1.5f);
            sources.Clear();
        }

        public Material CrystalMaterial => crystal;
        public float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
        public static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Polar(float deg, float r) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

        private Transform Child(string n) { var t = new GameObject(n).transform; t.SetParent(Group, false); return t; }

        private Material FloraMat(string id, Color a, Color b, Color ga, Color gb)
        {
            var m = CrystalRoomRetouch.Mat("M_Flora_" + id, "HJH/Theme2/CaveFlora");
            m.SetColor("_LeafViolet", a); m.SetColor("_LeafCyan", b); m.SetColor("_GlowViolet", ga); m.SetColor("_GlowCyan", gb);
            m.SetColor("_StemColor", Pal.Stem); m.SetColor("_RootColor", Pal.Root);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material RockMat(string name, Color c, float strata)
        {
            var m = CrystalRoomRetouch.Mat(name, "HJH/Theme2/Rock");
            m.SetColor("_Color", c); m.SetColor("_StrataColor", c * strata); m.SetColor("_TopColor", Color.Lerp(c, new Color(0.5f, 0.5f, 0.62f), 0.35f));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Lift(string name, float k)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(Crystal + name + ".mat");
            string path = Dir + name + "_Prop.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(src);
            foreach (var prop in new[] { "_Color", "_BaseColor", "_StrataColor", "_TopColor" })
                if (src.HasColor(prop)) { var c = src.GetColor(prop) * k; c.a = 1f; m.SetColor(prop, c); }
            EditorUtility.SetDirty(m);
            return m;
        }

        public bool Free(Vector2 p, float r)
        {
            foreach (var (c, cr) in Blocked) if ((c - p).sqrMagnitude < (cr + r) * (cr + r)) return false;
            return true;
        }

        private bool Fits(Vector2 p, float r, bool tall)
        {
            if (!Ground(p, r) || !Free(p, r)) return false;
            var (d, near) = Route(p);
            if (d < RouteGap + r * 0.6f) return false;
            return !tall || d > 9f || Vector2.Dot(p - near, Up) > -1f;
        }

        public bool Find(ref Vector2 p, float r, bool tall, float reach = 7f)
        {
            if (Fits(p, r, tall)) return true;
            for (float d = 0.5f; d <= reach; d += 0.5f)
            for (int a = 0; a < 24; a++)
            {
                var q = p + Polar(a * 15f, d);
                if (Fits(q, r, tall)) { p = q; return true; }
            }
            return false;
        }

        public GameObject Raw(string name, Vector3 pos, float yaw, float scale, bool alt = false, Vector3 tilt = default)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(CrystalRoomRetouch.Model(name), props);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(tilt.x, yaw, tilt.z));
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Pick(mats[i] != null ? mats[i].name : "Rock", alt);
                r.sharedMaterials = mats;
            }
            counts[name] = counts.TryGetValue(name, out var n) ? n + 1 : 1;
            return go;
        }

        private Material Pick(string n, bool alt)
        {
            if (n.Contains("Flora")) return alt ? floraAlt : flora;
            if (n.Contains("Crystal")) return crystal;
            if (n.Contains("Stone") || n.Contains("Rock")) return stone;
            if (n.Contains("Bark")) return bark;
            if (n.Contains("Cloth")) return cloth;
            if (n.Contains("LampGlow")) return AssetDatabase.LoadAssetAtPath<Material>("Assets/Members/HJH/05.Data/Theme2/Abyss/M_MineLamp_Glow.mat");
            return n.Contains("Wood") ? wood : metal;
        }

        public GameObject P(string name, Vector2 p, float yaw, float scale = 1f, bool alt = false, float reach = 7f)
        {
            float r = (Solid.TryGetValue(name, out var s0) ? s0 : 0.4f) * scale;
            if (!Find(ref p, r, Tall.Contains(name), reach)) { Missed++; return null; }
            Blocked.Add((p, r));
            if (Hidden(name)) return null;
            var go = Raw(name, new Vector3(p.x, Height(p), p.y), yaw, scale, alt);
            if (s0 > 0f) Block(go, Vector3.zero, s0);
            return go;
        }

        public static void Block(GameObject go, Vector3 center, float radius)
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = center + Vector3.up * 1.2f; cap.radius = radius; cap.height = Mathf.Max(2.6f, radius * 2f);
            var ob = go.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Capsule;
            ob.center = center + Vector3.up; ob.radius = radius; ob.height = 2f; ob.carving = true;
        }

        public GameObject Gate(string name, Vector2 p, float yaw, float scale, float footA, float footB)
        {
            var go = Raw(name, new Vector3(p.x, Height(p), p.y), yaw, scale);
            foreach (var x in new[] { footA, footB })
            {
                var foot = new GameObject("Foot");
                foot.transform.SetParent(go.transform, false);
                foot.transform.localPosition = new Vector3(x, 0, 0);
                Block(foot, Vector3.zero, 0.5f);
                Blocked.Add((XZ(foot.transform.position), 0.8f * scale));
            }
            return go;
        }

        public void Light(Vector2 p, float y, Color c, float range, float intensity) =>
            CrystalRoomRetouch.PointLight(lights, new Vector3(p.x, Height(p) + y, p.y), c, range, intensity);

        public void Glow(GameObject go, float y, Color c, float range = 7f, float intensity = 5f)
        {
            if (go == null) return;
            var p = XZ(go.transform.position) - Up * 0.8f;
            Light(p, y, c, range, intensity);
        }

        public bool Small(string name, Vector2 p, float scale, float hue, float space, float gap = 2.1f)
        {
            if (!Ground(p, 0.15f) || !Free(p, space) || Route(p).dist < gap) return false;
            Blocked.Add((p, space));
            Bake(name, new Vector3(p.x, Height(p), p.y), Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6)), scale, hue);
            return true;
        }

        public void Bake(string name, Vector3 pos, Quaternion rot, float scale, float hue)
        {
            var src = Load(name);
            var key = new Vector2Int(Mathf.FloorToInt(pos.x / 14f), Mathf.FloorToInt(pos.z / 14f));
                        bool leafy = name.StartsWith("Flora_") && !name.Contains("Shroom");
            float tone = R(-0.2f, 0.2f);
            if (Hidden(name)) return;
            if (!cells.TryGetValue(key, out var b)) cells[key] = b = new Batch();
            int v0 = b.V.Count;
            for (int i = 0; i < src.V.Length; i++)
            {
                b.V.Add(pos + rot * src.V[i] * scale);
                var n = rot * src.N[i];
                if (leafy) { if (n.y < 0) n = -n; n = Vector3.Lerp(n, Vector3.up, 0.45f).normalized; }
                b.N.Add(n);
                var c = src.C[i];
                b.C.Add(new Color(c.r, Mathf.Clamp01(c.g + tone), c.b, Mathf.Clamp01(hue + tone * 0.4f)));
                b.UV.Add(src.UV[i]);
            }
            foreach (var t in src.T) b.T.Add(v0 + t);
            counts[name] = counts.TryGetValue(name, out var k) ? k + 1 : 1;
        }

        public int Grove(Vector2 c, float radius, int count, float smin, float smax, float hue, float space, params string[] names)
        {
            int n = 0;
            for (int i = 0; i < count * 12 && n < count; i++)
            {
                float t = Mathf.Pow((float)Rng.NextDouble(), 0.7f);
                var p = c + Polar(R(0, 360), radius * t);
                if (Small(names[Rng.Next(names.Length)], p, Mathf.Lerp(smax, smin, t) * R(0.85f, 1.15f), hue, space)) n++;
            }
            return n;
        }

        public void Ring(Vector2 c, float radius, int count, float scale, float hue, string name)
        {
            for (int i = 0; i < count; i++)
                Small(name, c + Polar(i * 360f / count + R(-5, 5), radius * R(0.95f, 1.05f)), scale * R(0.8f, 1.2f), hue, 0.2f, 0f);
        }

        private static Source Load(string name)
        {
            if (sources.TryGetValue(name, out var s0)) return s0;
            var mf = CrystalRoomRetouch.Model(name).GetComponentInChildren<MeshFilter>();
            var m = mf.sharedMesh;
            var local = mf.transform.localToWorldMatrix;
            var src = new Source { V = m.vertices, N = m.normals, C = m.colors, UV = m.uv, T = m.triangles };
            for (int i = 0; i < src.V.Length; i++) { src.V[i] = local.MultiplyPoint3x4(src.V[i]); src.N[i] = local.MultiplyVector(src.N[i]).normalized; }
            return sources[name] = src;
        }

        public string Finish()
        {
            var g = Child("Flora");
            string asset = Dir + "Flora_" + Pal.Id + ".asset";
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
                r.sharedMaterial = flora;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            string log = $"{Pal.Id}: 식생 {tris} tris, 자리 못 찾음 {Missed} |";
            foreach (var kv in counts) log += $" {kv.Key}={kv.Value}";
            return log;
        }

        // The pristine scene is kept once; reruns start from it unless the scene was edited after the last run.
        public static bool OpenFresh(string scenePath, out Scene scene)
        {
            scene = default;
            string id = Path.GetFileNameWithoutExtension(scenePath), backup = BackupDir + id + ".unity.txt", stamp = BackupDir + id + ".hash.txt";
            Directory.CreateDirectory(BackupDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!File.Exists(backup)) File.Copy(scenePath, backup);
            else if (File.Exists(stamp) && File.ReadAllText(stamp) != Hash(scenePath)) { Debug.LogError("[Dress] 마지막 실행 뒤 직접 고친 씬이라 건너뜁니다: " + scenePath); return false; }
            else { File.Copy(backup, scenePath, true); AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate); }
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            return true;
        }

        public static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(BackupDir + Path.GetFileNameWithoutExtension(scene.path) + ".hash.txt", Hash(scene.path));
            AssetDatabase.SaveAssets();
        }

        private static string Hash(string path)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create()) return BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path)));
        }
    }
}
