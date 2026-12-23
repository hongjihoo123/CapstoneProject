using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HJH.EditorTools.Map
{
    public static class CrystalDressing
    {
        private const string Theme2 = "Assets/Members/HJH/05.Data/Theme2/";
        private static CrystalMapSpec s;
        internal static void Bind(CrystalMapSpec spec) => s = spec;
        private static DressKit k;
        private static Transform root;
        private static Vector2[] route;
        private static GameObject decalTemplate;
        private static Transform decals;

        [MenuItem("HJH/맵/2테마/개성 배치/A 버려진 광산 캠프")] private static void A() => Run(CrystalMaps.A(), Camp, MapA);
        [MenuItem("HJH/맵/2테마/개성 배치/B 죽은 뿌리와 벼락")] private static void B() => Run(CrystalMaps.B(), Roots, MapB);
        [MenuItem("HJH/맵/2테마/개성 배치/C 거대 수정")] private static void C() => Run(CrystalMaps.C(), Fungi, MapC);
        [MenuItem("HJH/맵/2테마/개성 배치/D 샘 정원")] private static void D() => Run(CrystalMaps.D(), Garden, MapD);
        [MenuItem("HJH/맵/2테마/개성 배치/E 지하수 습지")] private static void E() => Run(CrystalMaps.E(), Wetland, MapE);
        [MenuItem("HJH/맵/2테마/개성 배치/F 가라앉은 유적")] private static void F() => Run(CrystalMaps.F(), Ruins, MapF);
        [MenuItem("HJH/맵/2테마/개성 배치/A~F 전부")] private static void All() { A(); B(); C(); D(); E(); F(); }

        private static Color Rgb(float r, float g, float b) => new Color(r, g, b);
        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static readonly DressPalette Camp = new DressPalette
        {
            Id = "A", LeafA = Rgb(0.46f, 0.36f, 0.5f), LeafB = Rgb(0.5f, 0.36f, 0.3f), GlowA = Rgb(1.9f, 0.95f, 0.3f), GlowB = Rgb(1.9f, 0.7f, 0.25f),
            CrystalBody = Rgb(0.74f, 0.58f, 0.72f), CrystalDeep = Rgb(0.22f, 0.12f, 0.28f), CrystalGlow = Rgb(0.85f, 0.4f, 0.2f), Stone = Rgb(0.32f, 0.29f, 0.37f)
        };
        private static readonly DressPalette Roots = new DressPalette
        {
            Id = "B", LeafA = Rgb(0.6f, 0.22f, 0.46f), LeafB = Rgb(0.36f, 0.22f, 0.5f), GlowA = Rgb(1.9f, 0.55f, 1.25f), GlowB = Rgb(1.2f, 0.75f, 2.1f),
            CrystalBody = Rgb(0.84f, 0.4f, 0.74f), CrystalDeep = Rgb(0.26f, 0.06f, 0.3f), CrystalGlow = Rgb(0.9f, 0.12f, 0.6f), Bark = Rgb(0.27f, 0.17f, 0.23f), Stone = Rgb(0.3f, 0.24f, 0.36f)
        };
        private static readonly DressPalette Fungi = new DressPalette
        {
            Id = "C", LeafA = Rgb(0.56f, 0.3f, 0.66f), LeafB = Rgb(0.27f, 0.4f, 0.55f), GlowA = Rgb(0.35f, 1.4f, 1.3f), GlowB = Rgb(1.4f, 0.6f, 1.4f),
            CrystalBody = Rgb(0.66f, 0.58f, 0.92f), CrystalDeep = Rgb(0.15f, 0.12f, 0.38f), CrystalGlow = Rgb(0.3f, 0.5f, 0.9f), Stem = Rgb(0.52f, 0.48f, 0.66f)
        };
        private static readonly DressPalette Garden = new DressPalette
        {
            Id = "D", LeafA = Rgb(0.5f, 0.38f, 0.68f), LeafB = Rgb(0.2f, 0.56f, 0.6f), GlowA = Rgb(0.95f, 0.5f, 1.6f), GlowB = Rgb(0.35f, 1.5f, 1.7f)
        };
        private static readonly DressPalette Wetland = new DressPalette
        {
            Id = "E", LeafA = Rgb(0.18f, 0.5f, 0.52f), LeafB = Rgb(0.22f, 0.36f, 0.66f), GlowA = Rgb(0.6f, 1.8f, 1.15f), GlowB = Rgb(0.35f, 1.2f, 2f),
            CrystalBody = Rgb(0.4f, 0.66f, 0.92f), CrystalDeep = Rgb(0.06f, 0.16f, 0.4f), CrystalGlow = Rgb(0.1f, 0.5f, 0.9f), Stone = Rgb(0.4f, 0.39f, 0.42f)
        };
        private static readonly DressPalette Ruins = new DressPalette
        {
            Id = "F", LeafA = Rgb(0.32f, 0.36f, 0.62f), LeafB = Rgb(0.5f, 0.5f, 0.7f), GlowA = Rgb(0.8f, 1.35f, 2f), GlowB = Rgb(1.7f, 1.3f, 0.7f),
            CrystalBody = Rgb(0.55f, 0.65f, 0.88f), CrystalDeep = Rgb(0.18f, 0.2f, 0.46f), CrystalGlow = Rgb(0.3f, 0.5f, 1f), Stone = Rgb(0.42f, 0.43f, 0.56f)
        };

        private static void Run(CrystalMapSpec spec, DressPalette pal, Action build)
        {
            if (Application.isPlaying) { Debug.LogError("[Dress] 플레이 중에는 실행할 수 없습니다."); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[Dress] 열린 씬에 저장 안 된 변경이 있어 중단합니다."); return; }
            string original = SceneManager.GetActiveScene().path;
            s = spec;
            string path = "Assets/Members/HJH/01.Scene/Map_Crystal_Normal_" + s.Id + ".unity";
            if (DressKit.OpenFresh(path, out var scene))
            {
                root = null;
                foreach (var g in scene.GetRootGameObjects()) if (g.name == "Map_Crystal_Normal_" + s.Id) root = g.transform;
                route = s.Route ?? new[] { V(32, 9), V(33, 28), V(44, 42), V(56, 52), V(66, 56), V(76, 62), V(88, 73) };
                k = new DressKit(pal, root, s.Seed)
                {
                    Ground = (p, r) => FloorD(p) < -(r * 0.35f + 0.1f) && HoleDepth(p) < -(r * 0.6f + 0.15f) && !NearBridge(p, r),
                    Route = RouteDist
                };
                Base();
                build();
                Object.DestroyImmediate(decalTemplate);
                string log = k.Finish();
                DressKit.Save(scene);
                Debug.Log("[Dress] " + log);
            }
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        }

        internal static float FloorD(Vector2 p)
        {
            float d = s.Shapes[0].D(p);
            for (int i = 1; i < s.Shapes.Length; i++)
            {
                float b = s.Shapes[i].D(p), kk = s.Shapes[i].K, h = Mathf.Clamp01(0.5f + 0.5f * (b - d) / kk);
                d = Mathf.Lerp(b, d, h) - kk * h * (1 - h);
            }
            return d;
        }
        internal static Vector2 Normal(Vector2 p)
        {
            const float e = 0.25f;
            return new Vector2(FloorD(p + V(e, 0)) - FloorD(p - V(e, 0)), FloorD(p + V(0, e)) - FloorD(p - V(0, e))).normalized;
        }
        internal static float HoleDepth(Vector2 p) { float m = -99f; foreach (var h in s.Holes) m = Mathf.Max(m, h.Depth(p)); return m; }
        private static bool NearBridge(Vector2 p, float r)
        {
            foreach (var b in s.Bridges)
            {
                var d = p - b.C;
                if (Mathf.Abs(Vector2.Dot(d, b.Dir)) < b.HalfL + 1.6f + r && Mathf.Abs(Vector2.Dot(d, V(-b.Dir.y, b.Dir.x))) < b.HalfW + 0.2f + r) return true;
            }
            return false;
        }
        private static (float, Vector2) RouteDist(Vector2 p)
        {
            float best = float.MaxValue; var near = p;
            for (int i = 0; i < route.Length - 1; i++)
            {
                var a = route[i]; var ab = route[i + 1] - a;
                var q = a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = (p - q).magnitude;
                if (d < best) { best = d; near = q; }
            }
            return (best, near);
        }

        private static List<Vector2> Edge(float spacing, float inset, Func<Vector2, bool> ok = null)
        {
            var list = new List<Vector2>();
            for (float z = -5; z < 100; z += 0.5f)
            for (float x = -5; x < 110; x += 0.5f)
            {
                var p = V(x, z);
                if (Mathf.Abs(FloorD(p) + inset) > 0.3f || HoleDepth(p) > -0.5f || (ok != null && !ok(p))) continue;
                bool far = true;
                foreach (var o in list) if ((o - p).sqrMagnitude < spacing * spacing) { far = false; break; }
                if (far) list.Add(p);
            }
            for (int i = list.Count - 1; i > 0; i--) { int j = k.Rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
            return list;
        }
        private static bool Far(Vector2 p) => Vector2.Dot(Normal(p), k.Up) > 0.1f;
        private static float FaceIn(Vector2 p) { var n = -Normal(p); return Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg; }

        private static void Base()
        {
            foreach (Transform t in root.Find("Crystals"))
                CrystalRoomRetouch.SetMat(t.gameObject, k.CrystalMaterial);
            var cyan = CrystalRoomRetouch.CrystalMat("M_Facet_Cyan", Rgb(0.3f, 0.74f, 0.86f), Rgb(0.05f, 0.2f, 0.4f), Rgb(0.1f, 0.75f, 0.95f), 1.1f);
            foreach (Transform t in root.Find("Crystals"))
                if ((DressKit.XZ(t.position) - s.EndCrystal).magnitude < 4f) CrystalRoomRetouch.SetMat(t.gameObject, cyan);

            var pools = root.Find("MoodPools");
            if (pools != null) Object.DestroyImmediate(pools.gameObject);
            foreach (Transform t in root.Find("Lights"))
            {
                var l = t.GetComponent<Light>();
                if (l == null || l.color.r > 0.9f || (l.color.g > 0.85f && l.color.r < 0.5f)) continue;
                l.color = Color.Lerp(k.Pal.CrystalBody, Color.white, 0.15f);
                l.intensity = Mathf.Min(l.intensity, 3f);
            }

            decals = new GameObject("Decals").transform;
            decals.SetParent(k.Group, false);
            var old = root.Find("FloorDecals");
            decalTemplate = Object.Instantiate(old.Find("Decal_Crack").gameObject);
            for (int i = old.childCount - 1; i >= 0; i--)
            {
                var d = old.GetChild(i);
                bool keep = s.Id == "B" ? d.name != "Decal_SeokTanJagunk" : d.name == "Decal_Crack" && i % 2 == 0;
                if (!keep) Object.DestroyImmediate(d.gameObject);
            }

            var mine = root.Find("Mine");
            var lamps = new List<Transform>(); var drop = new List<GameObject>();
            foreach (Transform t in mine)
            {
                if (t.name == "MineLamp") lamps.Add(t);
                else if ("CEF".Contains(s.Id) || (s.Id == "B" && !t.name.Contains("Support") && !t.name.Contains("Timber"))) drop.Add(t.gameObject);
                else CrystalRoomRetouch.SetMat(t.gameObject, k.CrystalMaterial);
            }
            foreach (var d in drop) Object.DestroyImmediate(d);
            bool lit = s.Id == "A" || s.Id == "D";
            foreach (var t in lamps)
            {
                if (lit) { k.Raw("Prop_Lantern", t.position, t.eulerAngles.y, 1.2f); k.Blocked.Add((DressKit.XZ(t.position), 0.4f)); }
                Object.DestroyImmediate(t.gameObject);
            }
            if (!lit)
                for (int i = root.Find("Lights").childCount - 1; i >= 0; i--)
                {
                    var l = root.Find("Lights").GetChild(i).GetComponent<Light>();
                    if (l != null && l.color.r > 0.9f && l.color.b < 0.4f) Object.DestroyImmediate(l.gameObject);
                }

            foreach (var g in new[] { "Mine", "Crystals" })
                foreach (Transform t in root.Find(g))
                {
                    var rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0 || t.position.y < -3f) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    k.Blocked.Add((DressKit.XZ(b.center), Mathf.Min(1.6f, Mathf.Max(b.extents.x, b.extents.z) * 0.8f)));
                }
            foreach (var sh in s.Shrines) k.Blocked.Add((sh.p, 2.4f));
            foreach (var sp in s.Spawners) foreach (var p in sp.Points) k.Blocked.Add((p, 1f));
            k.Blocked.Add((s.Portal, 3.5f)); k.Blocked.Add((s.Altar, 2.2f)); k.Blocked.Add((s.Start, 3f));
        }

        private static GameObject SwapCover(int i, string name, float yaw, float scale, bool alt = false)
        {
            Transform best = null; float bd = 4f;
            foreach (Transform t in root.Find("Crystals"))
            {
                if (t.GetComponent<CapsuleCollider>() == null) continue;
                float d = (DressKit.XZ(t.position) - s.Cover[i]).magnitude;
                if (d < bd) { bd = d; best = t; }
            }
            if (best == null) { k.Missed++; return null; }
            var p = DressKit.XZ(best.position);
            foreach (Transform t in root.Find("Crystals"))
                if ((DressKit.XZ(t.position) - p).magnitude < 2.4f) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
            return k.Raw(name, new Vector3(p.x, 0, p.y), yaw, scale, alt);
        }

        private static void Moss(string id, Color dark, Color light, float seed, IEnumerable<Vector2> at, float min, float max, float fade = 0.85f)
        {
            var m = CrystalRoomRetouch.MossMat("Moss_" + id, dark, light, seed);
            foreach (var p in at) Decal(m, p, k.R(0, 360), k.R(min, max), fade);
        }

        private static void Decal(Material m, Vector2 p, float yaw, float w, float fade)
        {
            if (FloorD(p) > -0.4f || HoleDepth(p) > -0.8f) return;
            var d = Object.Instantiate(decalTemplate, decals);
            d.name = "Decal";
            d.transform.SetPositionAndRotation(new Vector3(p.x, 0.3f, p.y), Quaternion.Euler(90, yaw, 0));
            var pr = d.GetComponent<DecalProjector>();
            pr.material = m; pr.size = new Vector3(w, w * k.R(0.75f, 1f), pr.size.z); pr.fadeFactor = fade;
        }


        private static void MapA()
        {
            var amber = Rgb(1f, 0.58f, 0.24f);
            k.Hidden = n => n.Contains("Shroom");
            SwapCover(1, "Camp_Scaffold", 25, 1f);
            k.Glow(k.P("Camp_Firepit", V(23, 24.5f), 30, 1.15f), 1.3f, amber, 11f, 12f);
            k.P("Camp_Tent", V(18.5f, 23), 60, 1.45f);
            k.P("Camp_Tent", V(22.5f, 19), 5, 1.3f);
            k.P("Camp_Sacks", V(26.5f, 21), 140, 1.1f);
            k.P("Camp_Spool", V(27.5f, 25), 70, 1f);
            k.P("Camp_Sign", V(35.5f, 19.5f), 20, 1.15f);
            k.P("Camp_ToolRack", V(17, 46.5f), 200, 1.1f);
            k.P("Camp_CartBroken", V(21, 41), 110, 1.1f);
            k.P("Camp_Scaffold", V(26, 51), 175, 1.15f);
            k.P("Camp_Sacks", V(30.5f, 50), 20, 1f);
            k.P("Camp_Spool", V(47, 34), 10, 1.1f);
            k.P("Camp_Sacks", V(49, 30), 230, 1f);
            k.Glow(k.P("Prop_Lantern", V(48, 37), 200, 1.25f), 1.8f, amber, 9f, 8f);
            k.Glow(k.P("Prop_Lantern", V(57, 57), 140, 1.25f), 1.8f, amber, 9f, 8f);
            k.P("Camp_CartBroken", V(77, 57.5f), 300, 1f);
            k.P("Camp_Scaffold", V(83, 79), 150, 1.1f);
            k.Glow(k.P("Camp_Firepit", V(93, 66.5f), 80, 1f), 1.3f, amber, 10f, 10f);
            k.P("Camp_ToolRack", V(97, 70), 270, 1f);
            k.P("Camp_Sign", V(80, 70), 330, 1.1f);
            foreach (var (p, yaw) in new[] { (V(33.5f, 44), 40f), (V(14.5f, 30), 90f), (V(42, 24), 300f), (V(20, 48), 180f), (V(72, 66), 200f), (V(85, 65), 20f) })
                k.Glow(k.P("Prop_Lantern", p, yaw, 1.35f), 1.9f, amber, 10f, 9f);
            foreach (var (n2, p, yaw) in new[] { ("Camp_Sacks", V(35, 46), 70f), ("Camp_ToolRack", V(44, 26), 300f), ("Camp_Spool", V(13, 32), 20f), ("Camp_Sacks", V(74, 66.5f), 10f), ("Camp_CartBroken", V(39, 43), 60f), ("Camp_Sacks", V(16, 27), 200f), ("Camp_Spool", V(86, 81), 120f), ("Camp_Tent", V(48.5f, 25.5f), 280f) })
                k.P(n2, p, yaw, n2 == "Camp_Tent" ? 1.3f : 1.1f);
            k.P("Shroom_Log", V(43, 49), 20, 1f); k.P("Shroom_Log", V(38, 18), 120, 0.9f);
            foreach (var c in new[] { V(27, 20), V(30, 50.5f), V(48, 29), V(43, 48), V(82, 78) }) k.Grove(c, 2.6f, 6, 0.6f, 1.05f, 0.7f, 0.35f, "Flora_ShroomFlat", "Shroom_Ink");
            int n = 0; foreach (var e in Edge(7.5f, 1.1f, Far)) if (n++ < 9) k.Grove(e, 1.8f, 6, 0.55f, 0.9f, 0.2f, 0.3f, "Flora_Grass", "Flora_Bush");
            Moss("A", Rgb(0.2f, 0.15f, 0.17f), Rgb(0.33f, 0.24f, 0.22f), 12.3f, new[] { V(22, 23), V(19, 44), V(28, 49), V(47, 32), V(86, 76), V(93, 67), V(33, 15) }, 6f, 9f, 0.8f);
        }

        private static void MapB()
        {
            var pink = Rgb(1f, 0.42f, 0.8f);
            k.Gate("Root_Arch", V(76, 60.2f), 118, 1.2f, -2.35f, 2.45f);
            foreach (var e in Pick(Edge(18f, 1.2f, Far), 3)) k.P("Root_DeadTree", e, k.R(0, 360), k.R(0.95f, 1.2f), false, 3f);
            foreach (var e in Pick(Edge(12f, 0.7f, Far), 5)) k.P("Root_Tangle", e, k.R(0, 360), k.R(0.8f, 1.1f), false, 2.5f);
            k.Glow(k.P("Root_Fulgurite", V(56, 59.5f), 60, 1f), 1.4f, pink, 7f, 4.5f);
            k.P("Root_Pods", V(9, 13.5f), 40, 0.8f); k.P("Root_Pods", V(86, 77.5f), 200, 0.8f);
        }

        private static void MapC()
        {
            var teal = Rgb(0.35f, 0.95f, 0.9f);
            k.Hidden = n => n.Contains("Shroom");
            foreach (var (p, name, sc, lit) in new[] { (V(6, 46), "Shroom_Giant", 0.6f, true), (V(12, 58), "Shroom_Umbrella", 0.55f, false), (V(33, 70), "Shroom_Giant", 0.5f, true), (V(72.5f, 23.5f), "Shroom_Umbrella", 0.5f, false) })
            {
                var go = k.P(name, p, k.R(0, 360), sc, false, 4f);
                if (go == null) continue;
                if (lit) k.Glow(go, 1.2f, teal, 5f, 2.5f);
                k.Grove(DressKit.XZ(go.transform.position), 1.5f, 4, 0.35f, 0.55f, 0f, 0.3f, "Shroom_Ink", "Flora_ShroomTall");
            }
            foreach (var e in Pick(Edge(12f, 0.7f, Far), 5)) k.Grove(e, 1f, 3, 0.35f, 0.55f, 0f, 0.3f, "Flora_ShroomFlat", "Shroom_Ink");
            Moss("C", Rgb(0.13f, 0.11f, 0.25f), Rgb(0.28f, 0.2f, 0.42f), 7.7f, Pick(Edge(14f, 1.2f, Far), 4), 4f, 6f, 0.7f);
        }

        private static void MapD()
        {
            var pool = V(47, 32);
            Pool(0);
            var gem = CrystalRoomRetouch.CrystalMat("M_Facet_Cyan", Rgb(0.3f, 0.74f, 0.86f), Rgb(0.05f, 0.2f, 0.4f), Rgb(0.1f, 0.75f, 0.95f), 1.1f);
            var lm = k.P("Crystal_Landmark", V(52.2f, 36.8f), 200, 1.1f);
            if (lm != null) { CrystalRoomRetouch.SetMat(lm, gem); k.Glow(lm, 2.4f, Rgb(0.25f, 0.85f, 1f), 10f, 7f); }
            Lily(pool + DressKit.Polar(80, 2.9f), 0.8f);
            for (int i = 0; i < 60; i++)
            {
                float a = k.R(-70, 100);
                k.Small(Mathf.PerlinNoise(a * 0.05f + 8f, 3f) > 0.48f ? "Flora_Grass" : "Flora_Fern", pool + DressKit.Polar(a, 5f + k.R(0.3f, 1.9f)), k.R(0.75f, 1.1f), 1f, 0.42f);
            }
            foreach (var e in Pick(Edge(12f, 0.9f, p => Far(p) && (p - pool).magnitude > 10f), 5)) k.Grove(e, 1.4f, 5, 0.55f, 0.95f, 0f, 0.35f, "Flora_Fern", "Flora_Bush");
            Moss("D2", Rgb(0.09f, 0.2f, 0.29f), Rgb(0.15f, 0.4f, 0.44f), 8.4f, new[] { pool + DressKit.Polar(20, 7), pool + DressKit.Polar(320, 7) }, 5f, 6f, 0.7f);
        }

        private static void MapE()
        {
            var green = Rgb(0.45f, 1f, 0.75f);
            for (int i = 0; i < s.Holes.Length; i++) Pool(i);
            foreach (var h in s.Holes)
            {
                if (h.Radius > 0) { Lily(h.C + V(0.6f, -0.5f), 0.7f); k.Grove(h.C + k.Up * (h.Radius + 0.6f), 1f, 4, 0.7f, 0.95f, 0.3f, 0.35f, "Water_Reeds"); continue; }
                var perp = V(-h.Dir.y, h.Dir.x);
                foreach (var t in new[] { -6.5f, 5.5f })
                {
                    var c = h.C + h.Dir * t;
                    if (FloorD(c) < -0.6f) Lily(c, 0.6f);
                    k.Grove(c + perp * (h.HalfAcross + 0.7f), 1f, 4, 0.65f, 0.95f, 0f, 0.36f, "Water_Reeds", "Flora_Grass");
                }
            }
            var spots = Pick(Edge(15f, 1.4f, Far), 4);
            for (int i = 0; i < spots.Count; i++)
                if (i % 2 == 0) k.P("Water_Dripstone", spots[i], k.R(0, 360), 0.9f, false, 3f);
                else k.Glow(k.P("Water_TubeCoral", spots[i], k.R(0, 360), 1f, false, 3f), 1.2f, green, 5f, 2.5f);
            k.P("Water_Fossil", V(18, 17), 40, 1.3f);
        }

        private static void MapF()
        {
            var ice = Rgb(0.6f, 0.8f, 1f);
            for (int i = 0; i < 2; i++) { SwapCover(i, "Ruin_Obelisk", 45, 1.35f); k.Light(s.Cover[i] - k.Up * 2.4f, 1.6f, ice, 8f, 2.2f); }
            foreach (var b in s.Bridges)
            {
                var perp = V(-b.Dir.y, b.Dir.x); float yaw = Mathf.Atan2(b.Dir.x, b.Dir.y) * Mathf.Rad2Deg;
                foreach (var end in new[] { -1f, 1f })
                foreach (var sd in new[] { -1f, 1f })
                {
                    var p = b.C + b.Dir * (end * (b.HalfL + 1f)) + perp * (sd * (b.HalfW + 1f));
                    if (FloorD(p) > -0.15f) continue;
                    k.Blocked.Add((p, 0.7f));
                    var go = k.Raw("Ruin_Brazier", new Vector3(p.x, 0, p.y), yaw, 1.05f);
                    DressKit.Block(go, Vector3.zero, 0.45f);
                    if (sd > 0) k.Glow(go, 1.9f, ice, 7f, 4.5f);
                }
                for (int i = -1; i <= 1; i++)
                foreach (var sd in new[] { -1f, 1f })
                    Abyss(k.Rng.NextDouble() < 0.6 ? "Ruin_Pillar" : "Ruin_Obelisk", b.C + b.Dir * (i * 4.5f) + perp * (sd * k.R(6.5f, 9.5f)), -9.5f, k.R(1.7f, 2.4f), k.R(0, 90), false, new Vector3(k.R(-14, 14), 0, k.R(-14, 14)));
            }
            Colonnade(V(46, 38), 9.2f, 7.4f, 8, 1.1f);
            Colonnade(V(78, 60), 7.6f, 7.6f, 7, 1.15f);
            k.P("Ruin_PillarBroken", V(9, 19), 60, 1.1f); k.P("Ruin_Pillar", V(16, 22), 0, 1.05f); k.P("Ruin_Pillar", V(22, 10), 0, 0.9f);
            foreach (var (p, yaw) in new[] { (V(16, 13), 38f), (V(46.5f, 39), 52f), (V(43, 34.5f), 24f), (V(77, 59), 21f), (V(80, 62), 49f), (V(19.5f, 16.5f), 38f), (V(73.8f, 57), 35f) })
                k.Raw("Ruin_Slabs", new Vector3(p.x, -0.05f, p.y), yaw, k.R(0.95f, 1.2f));
            foreach (var p in new[] { V(10, 9), V(37, 33), V(55, 44), V(71, 64), V(86, 58) }) k.P("Ruin_Urns", p, k.R(0, 360), k.R(1f, 1.3f));
            k.Gate("Ruin_Arch", V(44, 47.5f), 0, 1.15f, -1.7f, 1.7f);
            foreach (var e in Edge(6f, 0.8f, Far)) k.Grove(e, 1.8f, 6, 0.5f, 0.95f, 0f, 0.3f, "Flora_Bush", "Flora_Bush", "Flora_Fern");
            Moss("F", Rgb(0.17f, 0.18f, 0.3f), Rgb(0.28f, 0.31f, 0.46f), 4.4f, Edge(8f, 1.6f, Far), 4f, 6f);
        }

        private static void Abyss(string name, Vector2 p, float y, float scale, float yaw, bool alt = false, Vector3 tilt = default) =>
            k.Raw(name, new Vector3(p.x, y, p.y), yaw, scale, alt, tilt);

        private static List<Vector2> Pick(List<Vector2> from, int count) => from.GetRange(0, Mathf.Min(count, from.Count));

        private static void Colonnade(Vector2 c, float rx, float ry, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + 0.5f) * 360f / count;
                var p = c + V(Mathf.Cos(a * Mathf.Deg2Rad) * rx, Mathf.Sin(a * Mathf.Deg2Rad) * ry);
                bool near = Vector2.Dot(p - c, k.Up) < 0f;
                k.P(near || i % 4 == 1 ? "Ruin_PillarBroken" : "Ruin_Pillar", p, -a, near ? 0.85f : scale, false, 2.5f);
            }
        }

        private static void Lily(Vector2 p, float scale) => k.Raw("Water_Lilies", new Vector3(p.x, -0.88f, p.y), k.R(0, 360), scale);

        private static void Pool(int hole)
        {
            var h = s.Holes[hole];
            var m = CrystalRoomRetouch.Mat("M_CavePool_" + s.Id + hole, "HJH/Theme2/CavePool");
            m.SetVector("_Center", new Vector4(h.C.x, h.C.y, h.Radius - 0.33f, 0));
            m.SetVector("_Box", h.Radius > 0 ? Vector4.zero : new Vector4(h.Dir.x, h.Dir.y, h.HalfAlong, h.HalfAcross - 0.33f));
            EditorUtility.SetDirty(m);

            var verts = new List<Vector3>(); var tris = new List<int>();
            var b = h.Bounds; const float st = 0.25f;
            for (float z = b.yMin - 0.5f; z < b.yMax + 0.5f; z += st)
            for (float x = b.xMin - 0.5f; x < b.xMax + 0.5f; x += st)
            {
                var c = V(x + st * 0.5f, z + st * 0.5f);
                if (h.Depth(c) < -0.4f || FloorD(c) > 0.25f) continue;
                int v = verts.Count;
                verts.Add(new Vector3(x, 0, z)); verts.Add(new Vector3(x, 0, z + st)); verts.Add(new Vector3(x + st, 0, z + st)); verts.Add(new Vector3(x + st, 0, z));
                tris.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = DressKit.Dir + "Water_" + s.Id + hole + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var w = root.Find("Water_" + hole);
            w.GetComponent<MeshFilter>().sharedMesh = mesh;
            w.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (h.Radius > 0) return;
            for (float t = -h.HalfAlong; t < h.HalfAlong; t += 0.25f)
            {
                var c = h.C + h.Dir * t;
                if (Mathf.Abs(FloorD(c)) > 0.13f) continue;
                for (int i = -1; i <= 1; i++)
                {
                    var q = c + V(-h.Dir.y, h.Dir.x) * (i * 1.5f);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Theme2 + "Wall/Kit/Prefabs/Rock_Boulder_" + (i == 0 ? "B" : "A") + ".prefab"), k.Group);
                    go.transform.SetPositionAndRotation(new Vector3(q.x, -1.5f, q.y), Quaternion.Euler(0, k.R(0, 360), 0));
                    go.transform.localScale = Vector3.one * k.R(0.8f, 1.1f);
                }
            }
        }
    }
}
