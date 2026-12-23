using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HJH.EditorTools.Map
{
    [InitializeOnLoad]
    public static class DressCheck
    {
        private const string Out = "Captures/theme2_plan/dress/";
        private const string Key = "HJH.DressPerf.";
        private const float Warm = 2.5f, Slice = 1f;
        private const int Slices = 6;
        private static readonly string[] Maps = { "Map_Crystal_Normal_A", "Map_Crystal_Normal_B", "Map_Crystal_Normal_C", "Map_Crystal_Normal_D", "Map_Crystal_Normal_E", "Map_Crystal_Normal_F" };

        private static GameObject group;
        private static float began, sum0, sum1, batch0, batch1;
        private static int n0, n1, frame;

        static DressCheck()
        {
            if (SessionState.GetInt(Key + "i", -1) >= 0) EditorApplication.update += Tick;
        }

        private static string PathOf(string m) => "Assets/Members/HJH/01.Scene/" + m + ".unity";
        private static GameObject Group() => Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.name == "Below").Select(t => t.gameObject).FirstOrDefault();

        [MenuItem("HJH/맵/배치 점검/길 막힘")]
        private static void Paths()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().isDirty) { Debug.LogError("[DressCheck] 플레이 중이거나 저장 안 된 씬"); return; }
            string original = SceneManager.GetActiveScene().path;
            var lines = new List<string>();
            foreach (var m in Maps)
            {
                const string temp = "Assets/Members/HJH/Test/Scenes/_DressCheckTemp.unity";
                File.Copy("Assets/Members/HJH/_RemovedBackup/2026-12-22_dressing/" + m + ".unity.txt", temp, true);
                AssetDatabase.ImportAsset(temp, ImportAssetOptions.ForceUpdate);
                var old = EditorSceneManager.OpenScene(temp, OpenSceneMode.Single);
                var from = old.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>()).First(t => t.name == "Player" && t.parent != null && t.parent.name.StartsWith("PlayerRig")).position;
                var before = Flood(from);
                var scene = EditorSceneManager.OpenScene(PathOf(m), OpenSceneMode.Single);
                AssetDatabase.DeleteAsset(temp);
                var goals = new List<(string, Vector3)>(); var player = Vector3.zero;
                foreach (var t in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>()))
                {
                    if (t.name == "Player" && t.parent != null && t.parent.name.StartsWith("PlayerRig")) player = t.position;
                    bool goal = t.name.Contains("Portal") && t.name != "Portals" || t.name.Contains("Altar") || t.name.Contains("Shrine") || t.name.StartsWith("Spawn") || t.name.Contains("SpawnPoint") || t.name.Contains("Spawner");
                    if (goal && !goals.Any(o => (o.Item2 - t.position).sqrMagnitude < 0.25f)) goals.Add((t.name, t.position));
                }
                var after = Flood(player);
                var lost = goals.Where(o => Near(before, o.Item2) && !Near(after, o.Item2)).Select(o => o.Item1).ToList();
                lines.Add($"{m}: 목표 {goals.Count}개 중 전 {goals.Count(o => Near(before, o.Item2))} / 후 {goals.Count(o => Near(after, o.Item2))}, 걷는 칸 {before.Count} -> {after.Count}, 새로 막힘 [{string.Join(", ", lost)}], 원래 못 가는 곳 [{string.Join(", ", goals.Where(o => !Near(before, o.Item2)).Select(o => o.Item1))}]");
            }
            File.WriteAllLines(Out + "paths.txt", lines);
            EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        }

        private static bool Near(HashSet<Vector2Int> s, Vector3 p)
        {
            for (int x = -5; x <= 5; x++) for (int z = -5; z <= 5; z++) if (s.Contains(new Vector2Int(Mathf.RoundToInt(p.x * 2) + x, Mathf.RoundToInt(p.z * 2) + z))) return true;
            return false;
        }

        private static HashSet<Vector2Int> Flood(Vector3 from)
        {
            Physics.SyncTransforms();
            var seen = new HashSet<Vector2Int>(); var bad = new HashSet<Vector2Int>(); var q = new Queue<(Vector2Int, float)>();
            var s = new Vector2Int(Mathf.RoundToInt(from.x * 2), Mathf.RoundToInt(from.z * 2));
            seen.Add(s); q.Enqueue((s, from.y));
            while (q.Count > 0 && seen.Count < 60000)
            {
                var (c, y) = q.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + d;
                    if (seen.Contains(n) || bad.Contains(n)) continue;
                    var p = new Vector3(n.x * 0.5f, y, n.y * 0.5f);
                    if (!NavMesh.SamplePosition(p, out var hit, 1.2f, NavMesh.AllAreas) || new Vector2(hit.position.x - p.x, hit.position.z - p.z).magnitude > 0.3f
                        || Physics.OverlapCapsule(hit.position + Vector3.up * 0.9f, hit.position + Vector3.up * 1.4f, 0.45f, ~0, QueryTriggerInteraction.Ignore).Any(k => !(k is TerrainCollider) && !k.transform.root.name.StartsWith("PlayerRig"))) { bad.Add(n); continue; }
                    seen.Add(n); q.Enqueue((n, hit.position.y));
                }
            }
            return seen;
        }

        [MenuItem("HJH/맵/배치 점검/프레임 전후 비교")]
        private static void Perf()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().isDirty) { Debug.LogError("[DressCheck] 플레이 중이거나 저장 안 된 씬"); return; }
            File.WriteAllText(Out + "perf.txt", "");
            SessionState.SetString(Key + "back", SceneManager.GetActiveScene().path);
            SessionState.SetInt(Key + "i", 0);
            EditorApplication.update += Tick;
            Next();
        }

        private static void Next()
        {
            EditorSceneManager.OpenScene(PathOf(Maps[SessionState.GetInt(Key + "i", 0)]), OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            int i = SessionState.GetInt(Key + "i", -1);
            if (i < 0) { EditorApplication.update -= Tick; return; }
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || !SessionState.GetBool(Key + "done", false)) return;
                SessionState.SetBool(Key + "done", false);
                if (++i < Maps.Length) { SessionState.SetInt(Key + "i", i); Next(); return; }
                SessionState.SetInt(Key + "i", -1);
                File.AppendAllText(Out + "perf.txt", "END\n");
                EditorSceneManager.OpenScene(SessionState.GetString(Key + "back", ""), OpenSceneMode.Single);
                return;
            }
            Application.runInBackground = true;
            if (SessionState.GetBool(Key + "done", false) || Time.frameCount == frame) return;
            frame = Time.frameCount;
            if (group == null) { group = Group(); began = Time.realtimeSinceStartup; sum0 = sum1 = batch0 = batch1 = 0; n0 = n1 = 0; Aim(); return; }
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            float t = Time.realtimeSinceStartup - began - Warm;
            if (t < 0) return;
            int s = (int)(t / Slice); bool on = s % 2 == 0;
            if (s >= Slices)
            {
                File.AppendAllText(Out + "perf.txt", $"{Maps[i]}: 배치 끔 {sum0 / n0 * 1000f:0.00}ms (배치수 {batch0 / n0:0}) / 켬 {sum1 / n1 * 1000f:0.00}ms (배치수 {batch1 / n1:0}), 프레임 {n0}+{n1}\n");
                SessionState.SetBool(Key + "done", true);
                EditorApplication.isPlaying = false;
                return;
            }
            if (group.activeSelf != on) group.SetActive(on);
            if (t - s * Slice < 0.4f) return;
            if (on) { sum1 += Time.unscaledDeltaTime; batch1 += UnityStats.batches; n1++; } else { sum0 += Time.unscaledDeltaTime; batch0 += UnityStats.batches; n0++; }
        }

        private static void Aim()
        {
            var cam = Camera.main;
            if (cam == null || group == null) return;
            foreach (var b in cam.GetComponents<MonoBehaviour>()) if (b.GetType().Name == "CinemachineBrain") b.enabled = false;
            var ps = group.GetComponentsInChildren<Renderer>().Select(r => r.bounds.center).Where(p => p.y > -13f).ToList();
            var c = ps.OrderByDescending(p => ps.Count(q => (q - p).sqrMagnitude < 144f)).First();
            cam.transform.rotation = Quaternion.Euler(55, 45, 0);
            cam.transform.position = c - cam.transform.forward * 22f;
        }
    }
}
